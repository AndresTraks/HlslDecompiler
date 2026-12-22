ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[21], dynamicIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_resource_texture2d (float,float,float,float) t1
dcl_input_ps linear v1.xy
dcl_input_ps linear v2.xyz
dcl_output o0
dcl_temps 3
sample_indexable(texture2d)(float,float,float,float) r0.xyz, v1.xyx, t1.xyz, s0
mad r0.xyz, r0.xyz, l(2, 2, 2, 0), l(-1, -1, -1, 0)
dp3 r0.w, r0.xyz, r0.xyz
rsq r0.w, r0.w
mul r0.xyz, r0.www, r0.xyz
mov r0.w, l(0)
mov r1.x, l(0)
loop
ige r1.y, r1.x, l(16)
breakc_nz r1.y
dp3 r1.y, cb0[r1.x].xyz, r0.xyz
lt r1.y, r1.y, l(0)
movc r1.yzw, r1.yyy, -cb0[r1.x].xyz, cb0[r1.x].xyz
mad r1.yzw, r1.yzw, cb0[16].xxx, v2.xyz
mul r2.xyz, r1.zzz, cb0[18].xyw
mad r2.xyz, cb0[17].xyw, r1.yyy, r2.xyz
mad r2.xyz, cb0[19].xyw, r1.www, r2.xyz
add r2.xyz, r2.xyz, cb0[20].xyw
div r1.yz, r2.xy, r2.zz
mad r1.yz, r1.yz, l(0, 0.5, -0.5, 0), l(0, 0.5, 0.5, 0)
sample_l_indexable(texture2d)(float,float,float,float) r1.y, r1.z, t0.x, s0, l(0)
add r1.z, r1.w, l(-0.0199999996)
ge r1.z, r1.z, r1.y
and r1.z, r1.z, l(0x3f800000)
add r1.y, -r1.y, v2.z
div_sat r1.y, cb0[16].x, |r1.y|
mad r1.w, r1.y, l(-2), l(3)
mul r1.y, r1.y, r1.y
mul r1.y, r1.y, r1.w
mad r0.w, r1.z, r1.y, r0.w
iadd r1.x, r1.x, l(1)
endloop
mad o0, -r0.w, l(0.0625, 0.0625, 0.0625, 0.0625), l(1, 1, 1, 1)
ret
