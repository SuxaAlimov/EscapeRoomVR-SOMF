"""Compile the actual painted-surface HLSL functions, independent of Unity's unavailable URP includes.
Usage: python this_file.py --compiler /path/to/glslangValidator --check-regression
This checks HLSL syntax/semantics in the shared portrait math, not complete Unity render variants.
"""
from pathlib import Path
import argparse,subprocess,tempfile,shutil
parser=argparse.ArgumentParser();parser.add_argument('--compiler',default=shutil.which('glslangValidator'));parser.add_argument('--check-regression',action='store_true');args=parser.parse_args()
if not args.compiler:raise SystemExit('Provide glslangValidator with --compiler to run the HLSL compile check.')
prefix='''#define half3 float3
Texture2D<float4> _BaseMap; SamplerState sampler_BaseMap;
Texture2D<float4> _ScareMap; SamplerState sampler_ScareMap;
#define SAMPLE_TEXTURE2D(textureName,samplerName,uv) textureName.Sample(samplerName,uv)
cbuffer PaintingState {float _Family,_Blood,_Turn,_BloodAge,_EffectAge;};
'''
entry='\nfloat4 Main(float2 uv:TEXCOORD0):SV_Target{return float4(Painting(uv),1);}\n'
def compile_functions(source,name,temp):
 body=source[source.index('   float Oval('):source.index('   half4 Frag(')]
 file=Path(temp)/(name+'.frag.hlsl');file.write_text(prefix+body+entry)
 return subprocess.run([args.compiler,'-D','-V','--target-env','vulkan1.1','-S','frag','-e','Main',str(file),'-o',str(Path(temp)/(name+'.spv'))],capture_output=True,text=True)
with tempfile.TemporaryDirectory(prefix='haunted-portrait-hlsl-') as temp:
 if args.check_regression:
  old=subprocess.check_output(['git','show','cb11b90:Assets/Shaders/HauntedPortrait.shader'],text=True)
  broken=compile_functions(old,'old_reserved_line',temp)
  assert broken.returncode!=0 and 'HLSL parsing failed' in broken.stdout,broken.stdout+broken.stderr
  print('PASS reproduced original compile failure: reserved HLSL identifier line')
 source=Path('Assets/Shaders/HauntedPortrait.shader').read_text()
 result=compile_functions(source,'fixed_portrait',temp)
 assert result.returncode==0,result.stdout+result.stderr
 print('PASS actual portrait HLSL functions compile to SPIR-V (blood, mouth and five family heads)')
code=Path('Assets/Scripts/HauntedPortrait.cs').read_text()
install=code.split('    public static void Install(')[1].split('    private void Initialize(')[0]
assert 'sharedMaterial=' not in install,'Ordinary copies must retain their original material'
assert 'if(!ActivateSurface())return;' in code and 'effectMaterial.shader.isSupported' in code
assert 'UnityEditor.ShaderUtil.ShaderHasError' in code and '#if UNITY_EDITOR' in code
print('PASS shader material is assigned only on first encounter, with original-material fallback')
print('NOT RUN: full Unity URP shader variants, Direct3D/Quest rendering or visual playtest')
