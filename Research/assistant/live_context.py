"""New live-only operational hints. Engine facts are not CLIP detections.

The frozen offline policy and published pilot measurements are unchanged.
"""
import math

POLICY_VERSION = 'live-context-v2-2026-12-14'


def clean_context(value, now):
    if not isinstance(value, dict):
        return None
    stamp = value.get('time_s')
    if not isinstance(stamp, (int, float)) or not math.isfinite(stamp) or not 0 <= now - stamp <= 1:
        return None
    allowed = ('token', 'target_id', 'target_kind', 'interact_key', 'visible_fragment_id',
               'fragment_picture_id', 'visible_fallen_picture_id', 'hiding_kind', 'hiding_key')
    result = {key: str(value.get(key, ''))[:160] for key in allowed}
    result['time_s'] = stamp
    result['chase_active'] = value.get('chase_active') is True
    result['in_reach'] = value.get('in_reach') is True
    if result['target_kind'] not in ('fragment', 'flashlight', 'golden_key', 'red_door', 'door', 'hiding', ''):
        result['target_kind'] = ''
    if result['hiding_kind'] not in ('barrel', 'wardrobe', ''):
        result['hiding_kind'] = ''
    return result


class ContextPolicy:
    def __init__(self):
        self.focus = ''
        self.focus_since = 0
        self.last_tip = -1e9
        self.last_safety = -1e9
        self.was_chasing = False
        self.shown = set()
        self.memories = {}
        self.pictures = {}
        self.completed_pictures = set()

    def remember(self, context, agent, now):
        fragment = context['visible_fragment_id']
        if fragment in agent.graph['fragment_ids'] and fragment not in agent.fragments:
            picture = context['fragment_picture_id']
            self.memories[fragment] = {'last_seen': now, 'picture': picture}
        picture = context['visible_fallen_picture_id']
        if picture and picture not in self.pictures:
            self.pictures[picture] = now
        # Once collected, it must never be suggested again, including after looking away.
        for fragment in list(self.memories):
            if fragment in agent.fragments or now - self.memories[fragment]['last_seen'] > 120:
                if fragment in agent.fragments and self.memories[fragment]['picture']:
                    self.completed_pictures.add(self.memories[fragment]['picture'])
                del self.memories[fragment]
        self.pictures = {key: stamp for key, stamp in self.pictures.items() if now - stamp <= 120}

    def choose(self, raw, agent, now):
        context = clean_context(raw, now)
        if context is None:
            return None
        self.remember(context, agent, now)
        if any(agent.context.values()):
            self.was_chasing = False
            return None
        chasing = context['chase_active']
        started_chase = chasing and not self.was_chasing
        self.was_chasing = chasing
        if chasing:
            # Safety interrupts puzzle cooldown. Do not show collection hints during pursuit.
            if started_chase or now - self.last_safety >= 15:
                self.last_safety = now
                place, key = context['hiding_kind'], context['hiding_key'] or 'E'
                text = ('Slendrina is chasing you. Break line of sight. ' +
                        ('Head for the ' + place + ' in view; aim at it and press ' + key + ' when close enough to hide.'
                         if place else 'Look for a barrel or wardrobe. Approach it, aim at it and press E to hide.'))
                return self.tip(text, 'safety', 'engine_chase_state', context, now, 3)
            return {'suppress_puzzle': True, 'reason': 'chase_in_progress'}
        if now - self.last_tip < 12:
            return None
        target = context['target_id'] + ':' + context['target_kind']
        if target != self.focus:
            self.focus, self.focus_since = target, now
        kind, key = context['target_kind'], context['interact_key']
        if kind and key and context['target_id'] and now - self.focus_since >= 2:
            signature = ('interaction', target, context['in_reach'])
            if signature not in self.shown:
                noun = {'fragment': 'golden fragment', 'flashlight': 'flashlight', 'golden_key': 'complete golden key',
                        'red_door': 'red exit door', 'door': 'door', 'hiding': context['hiding_kind'] or 'hiding place'}[kind]
                prefix = 'Aim at the ' + noun + '. ' if context['in_reach'] else 'Move closer to the ' + noun + ' and aim at it. '
                action = 'Press ' + key + (' to hide.' if kind == 'hiding' else ' to interact.' if kind in ('door', 'red_door') else ' to pick it up.')
                if kind == 'red_door' and 'take_final_key' not in agent.solved:
                    action += ' It needs all ten fragments and the complete golden key first.'
                self.shown.add(signature)
                return self.tip(prefix + action, 'interaction', 'camera_ray_and_game_control', context, now, 3,
                                context['visible_fragment_id'] if kind == 'fragment' else '')
        if 'collect_fragments' in agent.solved:
            return None
        # A remembered camera-visible fragment is stronger evidence than a general painting rule.
        for fragment, memory in sorted(self.memories.items(), key=lambda pair: -pair[1]['last_seen']):
            signature = ('memory', fragment)
            if memory['picture'] and now - memory['last_seen'] >= 8 and signature not in self.shown:
                self.shown.add(signature)
                return self.tip('A golden fragment was visible behind a fallen painting earlier, and it is not in your inventory yet. '
                                'Recheck that spot, aim at the fragment and press E when close enough.',
                                'painting_memory', 'remembered_camera_visibility_and_inventory', context, now, 3, fragment)
        for picture, first_seen in self.pictures.items():
            signature = ('painting', picture)
            known_items = [item for item, memory in self.memories.items() if memory['picture'] == picture]
            if now - first_seen >= 8 and signature not in self.shown and not known_items and picture not in self.completed_pictures:
                self.shown.add(signature)
                return self.tip('You passed a fallen painting. If you have not checked behind it, look there for a clue. '
                                'A fallen painting does not guarantee that a fragment remains.',
                                'painting_memory', 'observed_fallen_painting', context, now, 2)
        return None

    def tip(self, text, kind, source, context, now, level, item=''):
        self.last_tip = now
        return {'level': level, 'hint': text, 'hint_kind': kind, 'evidence_source': source,
                'requires_visual': False, 'context_time_s': context['time_s'],
                'context_token': context['token'], 'hint_item_id': item, 'reason': 'context_' + kind,
                'policy_version': POLICY_VERSION}
