ps_4_0
dcl_constantbuffer CB0[2], immediateIndexed
dcl_sampler s0, mode_comparison
dcl_sampler s1, mode_default
dcl_resource_texturecube (float,float,float,float) t0
dcl_resource_texture2d (float,float,float,float) t1
dcl_input_ps linear v1.xyz
dcl_input_ps linear v2.xyz
dcl_input_ps linear v3.xy
dcl_output o0
dcl_temps 3
dp3 r0.x, v2.xyz, v2.xyz
rsq r0.x, r0.x
mul r0.xyz, r0.xxx, v2.xyz
add r1.xyz, -v1.xyz, cb0[0].xyz
dp3 r0.w, r1.xyz, r1.xyz
sqrt r0.w, r0.w
div r1.xyz, r1.xyz, r0.www
div r0.w, r0.w, cb0[0].w
dp3_sat r0.x, r0.xyz, r1.xyz
mov r1.xyz, -r1.xyz
sample r2, v3.xyxx, t1, s1
mul r2.xyz, r2.xyz, cb0[1].xyz
mul r0.xyz, r0.xxx, r2.xyz
add r1.w, r0.w, -cb0[1].w
mov_sat r0.w, r0.w
add r0.w, -r0.w, l(1)
mul r0.w, r0.w, r0.w
sample_c_lz r1.x, r1.x, t0.x, s0, r1.w
mul r0.xyz, r0.xyz, r1.xxx
mul o0.xyz, r0.xyz, r0.www
mov o0.w, l(1)
ret
