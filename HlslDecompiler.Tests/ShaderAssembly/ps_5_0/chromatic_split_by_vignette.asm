ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v1.xy
dcl_output o0
dcl_temps 2
sample_indexable(texture2d)(float,float,float,float) r0.y, v1.y, t0.y, s0
add r1.xy, v1.xy, -cb0[0].xy
mad r1.zw, r1.xy, cb0[0].zz, v1.xy
sample_indexable(texture2d)(float,float,float,float) r0.x, r1.z, t0.x, s0
mad r1.zw, -r1.xy, cb0[0].zz, v1.xy
dp2 r0.w, r1.xy, r1.xy
mad r0.w, -r0.w, cb0[0].w, l(1)
sample_indexable(texture2d)(float,float,float,float) r0.z, r1.z, t0.z, s0
mul o0.xyz, r0.www, r0.xyz
mov o0.w, l(1)
ret
