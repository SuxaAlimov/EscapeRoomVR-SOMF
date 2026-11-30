"""Validate ONE actual exported session; no generated or claimed participant observations.
Usage: python Research/validate_session.py /path/to/session_...
Standard library only. JPEG SOF dimensions are checked, not full image decoding.
"""
import argparse,datetime,json,pathlib,struct,sys

def jpeg_size(path):
    with path.open('rb') as stream:
        if stream.read(2)!=b'\xff\xd8':raise ValueError('Not JPEG: '+str(path))
        while True:
            byte=stream.read(1)
            if not byte:raise ValueError('JPEG has no size marker: '+str(path))
            if byte!=b'\xff':continue
            marker=stream.read(1)
            while marker==b'\xff':marker=stream.read(1)
            if marker in [b'\xd8',b'\x01'] or (marker and 0xd0<=marker[0]<=0xd7):continue
            if not marker or marker in [b'\xda',b'\xd9']:raise ValueError('JPEG size missing: '+str(path))
            raw=stream.read(2)
            if len(raw)!=2:raise ValueError('Truncated JPEG')
            size=struct.unpack('>H',raw)[0]
            if size<2:raise ValueError('Invalid JPEG segment')
            if marker[0] in [0xc0,0xc1,0xc2,0xc3,0xc5,0xc6,0xc7,0xc9,0xca,0xcb,0xcd,0xce,0xcf]:
                data=stream.read(5)
                if len(data)!=5:raise ValueError('Truncated JPEG size')
                height,width=struct.unpack('>HH',data[1:]);return width,height
            stream.seek(size-2,1)

def validate(root):
    metadata=json.loads((root/'session_metadata.json').read_text(encoding='utf-8-sig'))
    session=metadata['session_id'];player=metadata['player_id']
    assert len(session)==len(player)==32 and all(c in '0123456789abcdef' for c in session+player),'Invalid anonymous UUIDs'
    assert metadata['state']=='closed','Session incomplete/failed: '+metadata.get('end_reason','')
    assert metadata['real_world_capture'] is False and metadata['passthrough_api_used'] is False
    events=[json.loads(line) for line in (root/'events.jsonl').read_text(encoding='utf-8-sig').splitlines() if line.strip()]
    assert events and events[0]['event_type']=='session_start' and events[-1]['event_type']=='session_end','Missing clean session boundaries'
    ids=set();frames={};last_event_time=-1;last_index=0
    origin=datetime.datetime.fromisoformat(metadata['start_utc'].replace('Z','+00:00'))
    for event in events:
        assert event['session_id']==session and event['player_id']==player
        assert event['event_id'] not in ids;ids.add(event['event_id'])
        index=int(event['event_id'].rsplit('_e',1)[1]);assert index>last_index;last_index=index
        assert event['time_s']>=last_event_time;last_event_time=event['time_s']
        stamp=datetime.datetime.fromisoformat(event['utc'].replace('Z','+00:00'))
        assert abs((stamp-origin).total_seconds()-event['time_s'])<.003,'Clock mismatch'
        if event['event_type']=='frame_saved':
            frame=event['frame'];assert frame['frame_id'] not in frames
            assert frame['capture_time_s']<=event['time_s']+.001
            relative=pathlib.PurePosixPath(frame['relative_path']);assert len(relative.parts)==2 and relative.parts[0]=='frames' and '..' not in relative.parts
            path=root.joinpath(*relative.parts);assert path.is_file(),'Missing image '+str(path)
            assert jpeg_size(path)==(frame['width'],frame['height'])==(metadata['image_width'],metadata['image_height'])
            assert len(frame['projection_row_major'])==16 and frame['pose']['valid']
            frames[frame['frame_id']]=frame
        previous=event.get('previous_frame_id','')
        if previous:
            assert previous in frames,'Reference to an unwritten/unmanifested frame'
            assert abs(frames[previous]['capture_time_s']-event['previous_frame_capture_time_s'])<.00001
    assert metadata['events_written']==len(events) and metadata['frames_written']==len(frames),'Metadata counters disagree with journal'
    assert metadata['writes_rejected']==0 and not metadata['writer_error'],'Data loss or writer failure'
    jpgs={p.name for p in (root/'frames').glob('*.jpg')};manifest={pathlib.PurePosixPath(f['relative_path']).name for f in frames.values()}
    assert jpgs==manifest,'Orphan or missing frame files'
    print('VALID SESSION:',len(events),'events,',len(frames),'images; synchronized timestamps and frame references checked')
    if not frames:print('NOTE: event-only session; review capture_skipped/frame_failed records before using for vision research.')
    if metadata['frames_failed']:print('NOTE:',metadata['frames_failed'],'frame failures; inspect the journal.')
    return metadata,events

if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('session',type=pathlib.Path);args=parser.parse_args()
    try:validate(args.session)
    except (AssertionError,ValueError,KeyError,OSError) as error:print('INVALID SESSION:',error,file=sys.stderr);sys.exit(1)
