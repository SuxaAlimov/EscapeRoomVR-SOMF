"""Frozen MobileNetV3-Small visual recurrence baseline, actual pretrained inference.

Uses torchvision's official download.pytorch.org weights. No text recognition,
object localization, player-gaze or calibrated stuck-state interpretation.
"""
import hashlib,json,time
from pathlib import Path
from .core import frame_manifest

def infer(session,events,output,limit=None,device='auto'):
    import torch,torchvision
    from torchvision.models import mobilenet_v3_small,MobileNet_V3_Small_Weights
    from PIL import Image,ImageStat
    frames=frame_manifest(events)
    if limit is not None:frames=frames[:limit]
    if not frames:raise ValueError('No frame manifest')
    output=Path(output);output.parent.mkdir(parents=True,exist_ok=True);session=Path(session)
    device=('cuda' if torch.cuda.is_available() else 'cpu') if device=='auto' else device
    if device=='cpu':torch.set_num_threads(min(4,torch.get_num_threads()))
    start=time.perf_counter();weights=MobileNet_V3_Small_Weights.IMAGENET1K_V1
    model=mobilenet_v3_small(weights=weights,progress=True).to(device).eval()
    preprocess=weights.transforms();history=[];records=[]
    with torch.inference_mode():
        for frame in frames:
            path=session/frame['relative_path'];raw=path.read_bytes()
            with Image.open(path) as im:
                im.load()
                if im.size!=(frame['width'],frame['height']):raise ValueError('Image size mismatch')
                mean_luma=ImageStat.Stat(im.convert('L')).mean[0]
                x=preprocess(im.convert('RGB')).unsqueeze(0).to(device)
            before=time.perf_counter();feature=model.avgpool(model.features(x)).flatten(1)
            feature=torch.nn.functional.normalize(feature,dim=1)[0].cpu()
            if device=='cuda':torch.cuda.synchronize()
            latency=time.perf_counter()-before
            # Exclude immediately adjacent frames: recurrence is not just temporal smoothness.
            candidates=[(f,v) for f,v in history if frame['capture_time_s']-f['capture_time_s']>=3]
            sims=[float(feature@v) for f,v in candidates]
            best=max(sims) if sims else None
            nearest=candidates[sims.index(best)][0]['frame_id'] if sims else None
            recurrent=best is not None and best>=.97
            category='unclear' if mean_luma<4 else 'repeated_view' if recurrent else 'new_view'
            record={'frame_id':frame['frame_id'],'capture_time_s':frame['capture_time_s'],'available_time_s':frame['available_time_s'],'relative_path':frame['relative_path'],'sha256':hashlib.sha256(raw).hexdigest(),'scores':{category:1.0},'score_semantics':'binary recurrence/visibility heuristic from pretrained embeddings; NOT object probability','engine':'mobilenet_v3_small_recurrence','cosine_similarity_to_prior':best,'nearest_prior_frame_id':nearest,'mean_luma':mean_luma,'inference_seconds':latency,'embedding':feature.tolist()}
            records.append(record);history.append((frame,feature));print(f"{len(records)}/{len(frames)} {frame['capture_time_s']:.2f}s {category} prior_cosine={best}",flush=True)
    output.write_text(''.join(json.dumps(x)+'\n' for x in records))
    provenance={'engine':'mobilenet_v3_small_recurrence','weights':str(weights),'weights_url':weights.url,'device':device,'torch':torch.__version__,'torchvision':torchvision.__version__,'frames':len(records),'embedding_dimensions':576,'cosine_threshold':.97,'minimum_revisit_gap_seconds':3,'visibility_mean_luma_threshold':4,'total_seconds_including_load':time.perf_counter()-start,'data':'user-supplied rendered-game session; study provenance not verified','scope':'frozen visual-feature recurrence, not semantic object recognition or VLM reasoning','threshold_status':'uncalibrated engineering defaults; not validated on labelled stuck episodes','license_note':'torchvision code BSD-3-Clause; ImageNet pretrained weights. Review dataset/model terms for study use; no weights redistributed.'}
    output.with_suffix('.provenance.json').write_text(json.dumps(provenance,indent=2));return records
