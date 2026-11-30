"""Safely unpack a local session ZIP. Never execute uploaded file content."""
import argparse,stat,zipfile
from pathlib import Path,PurePosixPath

def extract(archive,destination,max_bytes=512*1024*1024):
    destination=Path(destination).resolve()
    if destination.exists() and any(destination.iterdir()):raise ValueError('Choose a new empty destination')
    with zipfile.ZipFile(archive) as z:
        items=z.infolist()
        if len(items)>20000 or sum(x.file_size for x in items)>max_bytes:raise ValueError('Archive too large')
        names=set()
        for x in items:
            name=x.filename.replace('\\','/');p=PurePosixPath(name)
            if p.is_absolute() or '..' in p.parts or ':' in name or stat.S_ISLNK(x.external_attr>>16):raise ValueError('Unsafe ZIP member')
            target=destination.joinpath(*p.parts).resolve()
            if destination not in target.parents or target in names:raise ValueError('Unsafe/duplicate member')
            names.add(target)
        destination.mkdir(parents=True,exist_ok=True)
        for x in items:
            target=destination.joinpath(*PurePosixPath(x.filename.replace('\\','/')).parts)
            if x.is_dir():target.mkdir(parents=True,exist_ok=True)
            else:
                target.parent.mkdir(parents=True,exist_ok=True)
                with z.open(x) as source,target.open('xb') as output:
                    import shutil
                    shutil.copyfileobj(source,output)
    sessions=list(destination.rglob('session_metadata.json'))
    if len(sessions)!=1:raise ValueError('Expected exactly one session_metadata.json')
    root=sessions[0].parent
    if not (root/'events.jsonl').is_file() or not (root/'frames').is_dir():raise ValueError('Incomplete session')
    return root

if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('archive',type=Path);p.add_argument('destination',type=Path);a=p.parse_args();print(extract(a.archive,a.destination))
