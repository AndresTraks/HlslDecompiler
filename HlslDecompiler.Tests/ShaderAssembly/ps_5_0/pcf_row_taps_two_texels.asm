ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_sampler s0, mode_comparison
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v1.xyz
dcl_output o0
dcl_temps 2
mad r0, cb0[0].xyxy, l(-2, 0, -1, 0), v1.xyxy
sample_c_lz_indexable(texture2d)(float,float,float,float) r0.x, r0.x, t0.x, s0, v1.z
sample_c_lz_indexable(texture2d)(float,float,float,float) r0.y, r0.w, t0.x, s0, v1.z
add r0.x, r0.y, r0.x
sample_c_lz_indexable(texture2d)(float,float,float,float) r0.y, v1.y, t0.x, s0, v1.z
add r0.x, r0.y, r0.x
mad r1, cb0[0].xyxy, l(1, 0, 2, 0), v1.xyxy
sample_c_lz_indexable(texture2d)(float,float,float,float) r0.y, r1.y, t0.x, s0, v1.z
sample_c_lz_indexable(texture2d)(float,float,float,float) r0.z, r1.z, t0.x, s0, v1.z
add r0.x, r0.y, r0.x
add r0.x, r0.z, r0.x
mul o0, r0.x, l(0.200000003, 0.200000003, 0.200000003, 0.200000003)
ret
