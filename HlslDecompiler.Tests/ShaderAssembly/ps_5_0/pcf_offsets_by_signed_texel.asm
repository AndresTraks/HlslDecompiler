ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[5], immediateIndexed
dcl_sampler s0, mode_comparison
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v1.xyz
dcl_output o0.x
dcl_temps 2
mov r0.xyz, v1.xyz
mov r0.w, l(1)
dp4 r1.x, r0, cb0[0]
dp4 r1.y, r0, cb0[1]
dp4 r1.z, r0, cb0[2]
dp4 r0.x, r0, cb0[3]
div r0.xyz, r1.xyz, r0.xxx
mad r0.xy, r0.xy, l(0.5, -0.5, 0, 0), l(0.5, 0.5, 0, 0)
lt r1.xy, r0.xy, l(0, 0, 0, 0)
or r0.w, r1.y, r1.x
lt r1.xy, l(1, 1, 0, 0), r0.xy
or r1.x, r1.y, r1.x
or r0.w, r0.w, r1.x
if_nz r0.w
mov o0.x, l(1)
ret
endif
add r1.xy, r0.xy, -cb0[4].xy
add r0.z, r0.z, -cb0[4].z
sample_c_lz_indexable(texture2d)(float,float,float,float) r0.w, r1.x, t0.x, s0, r0.z
mad r1, cb0[4].xyxy, l(0, -1, 1, -1), r0.xyxy
sample_c_lz_indexable(texture2d)(float,float,float,float) r1.x, r1.x, t0.x, s0, r0.z
add r0.w, r0.w, r1.x
sample_c_lz_indexable(texture2d)(float,float,float,float) r1.x, r1.z, t0.x, s0, r0.z
add r0.w, r0.w, r1.x
mad r1, cb0[4].xyxy, l(-1, 0, 1, 0), r0.xyxy
sample_c_lz_indexable(texture2d)(float,float,float,float) r1.x, r1.x, t0.x, s0, r0.z
add r0.w, r0.w, r1.x
sample_c_lz_indexable(texture2d)(float,float,float,float) r1.x, r0.x, t0.x, s0, r0.z
add r0.w, r0.w, r1.x
sample_c_lz_indexable(texture2d)(float,float,float,float) r1.x, r1.z, t0.x, s0, r0.z
add r0.w, r0.w, r1.x
mad r1, cb0[4].xyxy, l(-1, 1, 0, 1), r0.xyxy
sample_c_lz_indexable(texture2d)(float,float,float,float) r1.x, r1.x, t0.x, s0, r0.z
add r0.w, r0.w, r1.x
sample_c_lz_indexable(texture2d)(float,float,float,float) r1.x, r1.z, t0.x, s0, r0.z
add r0.w, r0.w, r1.x
add r0.xy, r0.xy, cb0[4].xy
sample_c_lz_indexable(texture2d)(float,float,float,float) r0.x, r0.x, t0.x, s0, r0.z
add r0.x, r0.x, r0.w
mul o0.x, r0.x, l(0.111111112)
ret
