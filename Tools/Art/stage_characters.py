"""Re-export the project's CC0 Katcho characters and original skeletal actions for Unity.
Run: blender --background --python Tools/Art/stage_characters.py
"""
import bpy,json,shutil,uuid,math
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'Assets/Resources/StageCharacters';OUT.mkdir(parents=True,exist_ok=True)
SOURCES={
 'Butcher':('Hehe/JohnDoe.blend','Hehe/paintSkin03.png',{'idle':'idle','walk':'walk','punch':'attack','downfall':'death'}),
 'Pimp':('Dizzy/pimp_4exp.blend','Dizzy/pimp_x512_i24.png',{'idle':'idle','walk':'walk','attack':'attack','death':'death'}),
 'Trashy':('Mr_Trash/trash.blend','Mr_Trash/mr_trash_x256.png',{'trash_mode':'idle','trash_walk':'walk','trash_attack01':'attack','trash_knockout':'death'}),
 'MrPiggy':('mr_piggy/Piggy.blend','mr_piggy/mr_piggy_x256.png',{'piggy_idle':'idle','piggy_walk':'walk','piggy_attack01':'attack','piggy_attack02':'slam','piggy_guard':'guard','piggy_knockout':'death'})}

def meta(path,text):
 p=Path(str(path)+'.meta')
 if not p.exists():p.write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\n'+text,encoding='utf-8')
 return next(line.split(': ')[1] for line in p.read_text().splitlines() if line.startswith('guid: '))

def texture(path):
 return meta(path,'TextureImporter:\n  serializedVersion: 13\n  mipmaps:\n    enableMipMap: 0\n    sRGBTexture: 1\n  textureSettings:\n    filterMode: 0\n    aniso: 0\n    wrapU: 0\n    wrapV: 0\n    wrapW: 0\n  maxTextureSize: 1024\n  nPOTScale: 0\n  alphaIsTransparency: 0\n  textureType: 0\n  textureShape: 1\n  platformSettings:\n  - serializedVersion: 4\n    buildTarget: DefaultTexturePlatform\n    maxTextureSize: 1024\n    textureFormat: -1\n    textureCompression: 0\n')

model_template=(ROOT/'Assets/Resources/Weapons/Mielony/MielonyPSX.fbx.meta').read_text()
mat_template=(ROOT/'Assets/Resources/Enemies/Skeleton/Materials/Skeleton.mat').read_text()
report={}
for ident,(blend,tex,actions) in SOURCES.items():
 bpy.ops.wm.open_mainfile(filepath=str(ROOT/'Assets/ItchAssets/Free_Character'/blend))
 if bpy.context.object and bpy.context.object.mode!='OBJECT':bpy.ops.object.mode_set(mode='OBJECT')
 for obj in list(bpy.data.objects):
  if obj.type not in {'ARMATURE','MESH'} or obj.name=='unit':bpy.data.objects.remove(obj,do_unlink=True)
 for action in list(bpy.data.actions):
  if action.name not in actions:bpy.data.actions.remove(action)
 for action in list(bpy.data.actions):action.name=actions[action.name]
 arm=next(o for o in bpy.data.objects if o.type=='ARMATURE')
 if arm.animation_data:
  for track in list(arm.animation_data.nla_tracks):arm.animation_data.nla_tracks.remove(track)
 arm.animation_data_create();arm.animation_data.action=bpy.data.actions['idle']
 # Trashy ships a single pose for its quiet state; make its original pose a 1s hold.
 if bpy.data.actions['idle'].frame_range[1]==0:
  for bone in arm.pose.bones:
   for frame in (0,30):
    bone.keyframe_insert('location',frame=frame);bone.keyframe_insert('rotation_quaternion',frame=frame);bone.keyframe_insert('scale',frame=frame)
 bpy.context.scene.frame_set(0);bpy.context.scene.render.fps=30
 bpy.ops.object.select_all(action='SELECT')
 bpy.context.view_layer.objects.active=arm
 destination=OUT/(ident+'.fbx')
 bpy.ops.export_scene.fbx(filepath=str(destination),use_selection=True,object_types={'ARMATURE','MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',add_leaf_bones=False,use_armature_deform_only=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_force_startend_keying=True,bake_anim_simplify_factor=0.0,path_mode='STRIP',embed_textures=False)
 metadata=Path(str(destination)+'.meta')
 if not metadata.exists():
  import re
  text=re.sub(r'guid: [0-9a-f]{32}',lambda m:'guid: '+uuid.uuid4().hex,model_template,count=1).replace('animationType: 2','animationType: 1').replace('animationCompression: 1','animationCompression: 0')
  metadata.write_text(text)
 destination_tex=OUT/(ident+'.png');shutil.copy2(ROOT/'Assets/ItchAssets/Free_Character'/tex,destination_tex);guid=texture(destination_tex)
 mat=mat_template.replace('m_Name: Skeleton','m_Name: '+ident).replace('abec1655a764747aabc05f4e928822ef',guid).replace('_Glossiness: 0.1','_Glossiness: 0')
 (OUT/(ident+'.mat')).write_text(mat);meta(OUT/(ident+'.mat'),'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
 report[ident]={'source':blend,'texture':tex,'animations':{a.name:list(a.frame_range) for a in bpy.data.actions},'triangles':sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in bpy.data.objects if o.type=='MESH'),'bones':len(arm.data.bones)}
meta(OUT,'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n')
(ROOT/'Tools/Art/stage-characters.json').write_text(json.dumps(report,indent=2))
