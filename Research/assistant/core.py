"""Causal, conservative prototype: evidence -> graph progress -> graded hint.

CLIP scores are relative similarities, never probabilities of task completion.
Telemetry is an explicitly separate condition, not a vision-only result.
"""
import json
import math
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]

def load_graph(path=None):
    graph=json.loads(Path(path or ROOT/'puzzle_graph.json').read_text())
    nodes={x['id']:x for x in graph['nodes']}
    if len(nodes)!=len(graph['nodes']):raise ValueError('Duplicate node')
    seen=set()
    for node in graph['nodes']:
        if not set(node['prerequisites'])<=seen:raise ValueError('Not a topologically sorted DAG')
        if set(node['hints'])!={'1','2','3'}:raise ValueError('Missing graded hints')
        seen.add(node['id'])
    return graph

def read_events(path):
    events=[json.loads(x) for x in Path(path).read_text(encoding='utf-8-sig').splitlines() if x.strip()]
    if any(not math.isfinite(x['time_s']) or x['time_s']<0 for x in events):raise ValueError('Invalid timestamp')
    if any(b['time_s']<a['time_s'] for a,b in zip(events,events[1:])):raise ValueError('Unordered events')
    return events

def frame_manifest(events):
    frames=[dict(x['frame'],available_time_s=x['time_s']) for x in events if x['event_type']=='frame_saved']
    if len({x['frame_id'] for x in frames})!=len(frames):raise ValueError('Duplicate frame IDs')
    for f in frames:
        p=Path(f['relative_path'])
        if p.is_absolute() or '..' in p.parts or len(p.parts)!=2 or p.parts[0]!='frames':raise ValueError('Unsafe image path')
    return sorted(frames,key=lambda x:x['capture_time_s'])

class Assistant:
    def __init__(self,graph=None,mode='graph_vision',style='expert',idle_seconds=None,cooldown=30,min_observations=1):
        self.graph=graph or load_graph()
        if mode not in ('vision_only','graph_vision','graph_events','graph_multimodal','multimodal_generic','idle_timer'):raise ValueError('Unknown condition')
        if style not in ('expert','companion'):raise ValueError('Unknown style')
        self.mode,self.style=mode,style
        self.threshold=idle_seconds if idle_seconds is not None else (45 if style=='expert' else 25)
        if self.threshold<=0 or cooldown<0:raise ValueError('Invalid timing configuration')
        self.cooldown=cooldown;self.last_hint=-1e9;self.last_progress=0;self.last_action=0
        self.solved=set();self.attempted=set();self.fragments=set();self.visual={};self.last_visual=-1e9
        self.last_frame='';self.last_visual_progress=0;self.last_tick=-1;self.last_category=None
        self.context={'menu':False,'hiding':False,'suspended':False,'terminal':False,'forest':False}
        self.failures={};self.hint_counts={};self.warnings=[]
        if type(min_observations) is not int or min_observations<1:raise ValueError('Invalid minimum observations')
        self.min_observations=min_observations;self.stable_observations=0;self.observed_frame_ids=set()

    @property
    def uses_actions(self):return self.mode in ('graph_events','graph_multimodal','multimodal_generic','idle_timer')
    @property
    def uses_vision(self):return self.mode in ('vision_only','graph_vision','graph_multimodal','multimodal_generic')

    def event(self,e):
        t=e['time_s'];kind=e['event_type']
        # The lifecycle gate is common to all methods; it is not puzzle evidence.
        if self.context['terminal']:
            if kind not in ('session_end','frame_saved'):self.warnings.append('post_terminal:'+kind)
            return
        if kind in ('player_death','escape_success','session_end'):
            self.context['terminal']=True;return
        if kind=='state_sample':
            p=e.get('pose',{})
            self.context.update(menu=p.get('menu_visible',False),hiding=p.get('is_hiding',False),suspended=p.get('input_suspended',False))
        if kind=='hiding_enter_started':self.context['suspended']=True
        if kind=='hiding_entered':self.context.update(hiding=True,suspended=False)
        if kind in ('hiding_exited','hiding_enter_failed'):self.context.update(hiding=False,suspended=False)
        if kind=='maze_exit':
            self.context['forest']=True
            if self.uses_actions:self.solved.update(('collect_fragments','take_final_key','unlock_red_exit','leave_maze'))
        if not self.uses_actions:return
        if e.get('actor')=='player' and kind in ('interaction_attempt','door_interaction','key_fragment_collection','flashlight_pickup','flashlight_toggle','inventory_changed','hiding_exited','puzzle_interaction'):
            self.last_action=t
        before=(len(self.solved),len(self.fragments))
        action=e.get('action','');out=e.get('outcome','');item=e.get('item_id','')
        if out=='success':
            if kind=='inventory_changed' and action=='add_fragment' and item in self.graph['fragment_ids']:self.fragments.add(item)
            if kind=='key_fragment_collection' and item in self.graph['fragment_ids']:self.fragments.add(item)
            if len(self.fragments)==10:self.solved.add('collect_fragments')
            if kind=='flashlight_pickup':self.solved.add('take_flashlight')
            if kind=='puzzle_interaction' and action=='take_final_key':self.solved.update(('collect_fragments','take_final_key'))
            if kind=='puzzle_interaction' and action=='unlock_red_exit':self.solved.update(('collect_fragments','take_final_key','unlock_red_exit'))
            if kind=='inventory_changed' and action=='add_key' and item=='OptionalCarKey':self.solved.add('car_key')
        if kind=='puzzle_interaction' and out=='failure':
            node={'unlock_red_exit':'unlock_red_exit','take_final_key':'take_final_key','board_car':'car_key'}.get(action)
            if node:self.attempted.add(node);self.failures[node]=self.failures.get(node,0)+1
        if before!=(len(self.solved),len(self.fragments)):self.last_progress=t

    def observe(self,record,now):
        if not self.uses_vision:return
        if record['capture_time_s']>now or record.get('available_time_s',record['capture_time_s'])>now:raise ValueError('Future visual evidence')
        if record['frame_id'] in self.observed_frame_ids:raise ValueError('Duplicate visual frame')
        if record['capture_time_s']<self.last_visual:raise ValueError('Unordered visual evidence')
        scores=record['scores']
        if not scores or any(not math.isfinite(v) or v<0 or v>1 for v in scores.values()):raise ValueError('Invalid relative scores')
        ranked=sorted(scores,key=scores.get,reverse=True)
        margin=scores[ranked[0]]-(scores[ranked[1]] if len(ranked)>1 else 0)
        self.visual={ranked[0]:scores[ranked[0]]} if scores[ranked[0]]>=.24 and margin>=.04 and ranked[0] not in ('unclear','new_view') else {}
        previous_time=self.last_visual
        self.last_visual=record['capture_time_s'];self.last_frame=record['frame_id']
        self.observed_frame_ids.add(record['frame_id'])
        category=next(iter(self.visual),None)
        self.stable_observations=(self.stable_observations+1 if category==self.last_category and self.last_visual-previous_time<=3 else 1) if category else 0
        if category and category!=self.last_category:self.last_visual_progress=now
        self.last_category=category

    def tick(self,t):
        if t<self.last_tick:raise ValueError('Time moved backwards')
        self.last_tick=t
        result={'time_s':t,'condition':self.mode,'style':self.style,'level':0,'hint':'','node':None,'reason':'','frame_id':self.last_frame,'visual_evidence':self.visual.copy(),'progress':{n['id']:('solved' if n['id'] in self.solved else 'attempted' if n['id'] in self.attempted else 'unknown') for n in self.graph['nodes']},'fragment_count':len(self.fragments) if self.uses_actions else None}
        if any(self.context.values()):result['reason']='context_suppressed';return result
        if t-self.last_hint<self.cooldown:result['reason']='cooldown';return result
        if self.mode=='idle_timer':
            if t-self.last_action<self.threshold:result['reason']='recent_player_action';return result
            result.update(level=1,hint='Try a different approach or inspect another part of the room.',reason='idle_timer');self.last_hint=t;return result
        if self.uses_vision and (t-self.last_visual>3 or not self.visual):result['reason']='uncertain_or_missing_visual_evidence';return result
        if self.uses_vision and self.stable_observations<self.min_observations:result['reason']='awaiting_visual_confirmation';return result
        anchor=self.last_progress if self.uses_actions else self.last_visual_progress
        if t-anchor<self.threshold:result['reason']='insufficient_stagnation';return result
        if self.mode=='multimodal_generic':
            # Matched inputs and common event-state extractor; only the hint
            # selection policy omits graph prerequisites and node hint text.
            # This is a policy control, not removal of every game fact.
            count=self.hint_counts.get('__generic__',0);level=min(3,1+count)
            cue=next(iter(self.visual)).replace('_',' ')
            hints={1:'Consider inspecting a different visible object.',
                   2:'The image suggests '+cue+'. Try examining that area more closely.',
                   3:'Approach a visible object and try the interaction control, then inspect another area if it has no effect.'}
            result.update(level=level,hint=hints[level],reason='generic_multimodal_stagnation')
            self.hint_counts['__generic__']=count+1;self.last_hint=t
            return result
        if self.mode=='vision_only':
            cue=next(iter(self.visual));text={'painting':'Inspect the visible painting more closely.','red_door':'Look around the visible door for clues.','key_fragment':'Look more closely at the small golden object.'}.get(cue,'Inspect a nearby object or try another area.')
            result.update(level=1,hint=text,reason='visual_repetition_heuristic');self.last_hint=t;return result
        candidates=[n for n in self.graph['nodes'] if n['id'] not in self.solved and n['scope']=='main' and set(n['prerequisites'])<=self.solved]
        if self.uses_vision:
            # Without action confirmation, do not claim a visual glimpse solved a puzzle.
            candidates=[n for n in candidates if set(n['visual_cues'])&set(self.visual)]
            # A visible exit also supports explaining its unmet collection/key rule.
            # Never infer possession from the image or reveal a hidden item location.
            if not candidates and 'red_door' in self.visual:
                candidates=[n for n in self.graph['nodes'] if n['id'] not in self.solved and n['scope']=='main' and set(n['prerequisites'])<=self.solved][:1]
        if not candidates:result['reason']='no_supported_graph_step';return result
        node=candidates[0];key=node['id'];count=self.hint_counts.get(key,0)
        level=min(3,1+count) if self.uses_actions else 1
        result.update(level=level,node=key,hint=node['hints'][str(level)],reason='graph_stagnation_heuristic')
        self.hint_counts[key]=count+1;self.last_hint=t
        return result

def replay(events,evidence=None,mode='graph_events',style='expert',idle_seconds=None,cooldown=30,min_observations=1):
    agent=Assistant(mode=mode,style=style,idle_seconds=idle_seconds,cooldown=cooldown,min_observations=min_observations)
    evidence=sorted(evidence or [],key=lambda x:max(x['capture_time_s'],x.get('available_time_s',x['capture_time_s'])))
    decisions=[];i=j=0
    end=events[-1]['time_s'] if events else 0
    times=sorted(set([float(x) for x in range(int(end)+1)]+[end]))
    for t in times:
        while i<len(events) and events[i]['time_s']<=t:agent.event(events[i]);i+=1
        while j<len(evidence) and max(evidence[j]['capture_time_s'],evidence[j].get('available_time_s',evidence[j]['capture_time_s']))<=t:
            agent.observe(evidence[j],t);j+=1
        decisions.append(agent.tick(t))
    return decisions,agent.warnings
