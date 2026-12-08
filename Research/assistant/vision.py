"""Real pretrained CLIP image/text inference; no fake or random fallback.

Closed-set view recognition only: not localization, task completion or gaze.
Scores are softmax similarities over this particular candidate list.
"""
import hashlib
import json
import time
from pathlib import Path
from .core import frame_manifest

MODEL='openai/clip-vit-base-patch32'
# Pin the public model snapshot, not the mutable main branch.
REVISION='3d74acf9a28c67741b2f4f2ea7635f0aaf6f0268'
LABELS={
 'corridor':'a first person view of a dark corridor or room in a horror video game',
 'flashlight':'a handheld flashlight lying on a table in a dark room',
 'flashlight_beam':'a bright flashlight beam shining on a wall or floor',
 'key_fragment':'a small golden key fragment lying on furniture or the floor',
 'golden_key':'a complete golden key floating in front of the player',
 'red_door':'a closed red wooden door in a dark house',
 'painting':'a framed painting hanging on a wall in a dark house',
 'wardrobe':'a wooden wardrobe or a barrel used as a hiding place',
 'forest':'a rainy forest at night outside a house',
 'car_key':'a small car key with a black plastic fob',
 'unclear':'a nearly black or unclear image with no recognizable object',
}

def load_checkpoint(model_type,torch_version,model_revision=REVISION):
    """The pinned official snapshot contains pytorch_model.bin, not safetensors.

    Keep the revision pinned and require modern PyTorch; do not bypass the
    transformers weights-only loading/version checks for older torch builds.
    """
    from packaging.version import Version
    if Version(torch_version.split('+')[0])<Version('2.6.0'):
        raise RuntimeError('This CLIP checkpoint requires PyTorch >= 2.6.0. Use a current Colab runtime; do not disable the weight-loading safety checks.')
    return model_type.from_pretrained(MODEL,revision=model_revision,use_safetensors=False)

def infer(session,events,output,limit=None,device='auto',model_revision=REVISION):
    import torch
    from PIL import Image
    from transformers import CLIPModel,CLIPProcessor
    import transformers
    session=Path(session);output=Path(output);output.parent.mkdir(parents=True,exist_ok=True)
    frames=frame_manifest(events)
    if limit is not None:frames=frames[:limit]
    if not frames:raise ValueError('No image manifest entries')
    device=('cuda' if torch.cuda.is_available() else 'cpu') if device=='auto' else device
    if device=='cpu':torch.set_num_threads(min(4,torch.get_num_threads()))
    start=time.perf_counter()
    processor=CLIPProcessor.from_pretrained(MODEL,revision=model_revision,use_fast=False)
    print('Loading pinned CLIP pytorch_model.bin checkpoint...',flush=True)
    model=load_checkpoint(CLIPModel,torch.__version__,model_revision).to(device).eval()
    labels=list(LABELS)
    text=processor(text=list(LABELS.values()),return_tensors='pt',padding=True).to(device)
    records=[]
    with torch.inference_mode():
        text_features=model.get_text_features(**text);text_features/=text_features.norm(dim=-1,keepdim=True)
        for f in frames:
            p=session/f['relative_path'];raw=p.read_bytes()
            with Image.open(p) as im:
                im.load()
                if im.size!=(f['width'],f['height']):raise ValueError('Image size mismatch')
                inputs=processor(images=im.convert('RGB'),return_tensors='pt').to(device)
            before=time.perf_counter()
            features=model.get_image_features(**inputs);features/=features.norm(dim=-1,keepdim=True)
            scores=(model.logit_scale.exp()*features@text_features.T).softmax(dim=-1)[0].cpu().tolist()
            if device=='cuda':torch.cuda.synchronize()
            latency=time.perf_counter()-before
            record={'frame_id':f['frame_id'],'capture_time_s':f['capture_time_s'],'available_time_s':f['available_time_s'],'relative_path':f['relative_path'],'sha256':hashlib.sha256(raw).hexdigest(),'scores':dict(zip(labels,scores)),'inference_seconds':latency}
            records.append(record)
            print(f"{len(records)}/{len(frames)} t={f['capture_time_s']:.2f}s: {max(record['scores'],key=record['scores'].get)}",flush=True)
    output.write_text(''.join(json.dumps(x)+'\n' for x in records))
    provenance={'model':MODEL,'revision':model_revision,'checkpoint_format':'pytorch_model.bin; PyTorch >= 2.6 required','device':device,'torch':torch.__version__,'transformers':transformers.__version__,'frames':len(records),'total_seconds_including_load':time.perf_counter()-start,'candidate_prompts':LABELS,'score_semantics':'relative closed-set softmax similarity; not calibrated confidence','data':'user-supplied rendered-game session; study provenance not verified','license_note':'Review the model card and weight licence for study use; no model weights redistributed'}
    output.with_suffix('.provenance.json').write_text(json.dumps(provenance,indent=2))
    return records
