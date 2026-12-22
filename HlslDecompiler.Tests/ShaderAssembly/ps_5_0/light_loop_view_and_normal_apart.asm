ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[33], dynamicIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v1.xyz
dcl_input_ps linear v2.xyz
dcl_input_ps linear v3.xy
dcl_output o0
dcl_temps 6
dp3 r0.x, v2.xyz, v2.xyz
rsq r0.x, r0.x
mul r0.xyz, r0.xxx, v2.xyz
add r1.xyz, -v1.xyz, cb0[32].yzw
dp3 r0.w, r1.xyz, r1.xyz
rsq r0.w, r0.w
mov r2.xyz, l(0, 0, 0, 0)
mov r1.w, l(0)
loop
uge r2.w, r1.w, cb0[32].x
breakc_nz r2.w
ishl r2.w, r1.w, l(1)
add r3.xyz, -v1.xyz, cb0[r2.w].xyz
dp3 r3.w, r3.xyz, r3.xyz
sqrt r3.w, r3.w
div r3.xyz, r3.xyz, r3.www
div r3.w, r3.w, cb0[r2.w].w
add_sat r3.w, -r3.w, l(1)
mad r4.xyz, r1.xyz, r0.www, r3.xyz
dp3 r4.w, r4.xyz, r4.xyz
rsq r4.w, r4.w
mul r4.xyz, r4.www, r4.xyz
mul r3.w, r3.w, r3.w
mul r5.xyz, r3.www, cb0[r2.w + 1].xyz
dp3_sat r2.w, r0.xyz, r3.xyz
dp3_sat r3.x, r0.xyz, r4.xyz
log r3.x, r3.x
mul r3.x, r3.x, l(32)
exp r3.x, r3.x
add r2.w, r2.w, r3.x
mad r2.xyz, r5.xyz, r2.www, r2.xyz
iadd r1.w, r1.w, l(1)
endloop
sample_indexable(texture2d)(float,float,float,float) r0.xyz, v3.xyx, t0.xyz, s0
mul o0.xyz, r0.xyz, r2.xyz
mov o0.w, l(1)
ret
