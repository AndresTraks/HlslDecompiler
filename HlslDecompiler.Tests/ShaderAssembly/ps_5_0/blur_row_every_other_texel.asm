ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v1.xy
dcl_output o0
dcl_temps 3
mad r0, cb0[0].xyxy, l(-4, 0, -2, 0), v1.xyxy
sample_indexable(texture2d)(float,float,float,float) r1, r0.xyxx, t0, s0
sample_indexable(texture2d)(float,float,float,float) r0, r0.zwzz, t0, s0
add r0, r0, r1
sample_indexable(texture2d)(float,float,float,float) r1, v1.xyxx, t0, s0
add r0, r0, r1
mad r1, cb0[0].xyxy, l(2, 0, 4, 0), v1.xyxy
sample_indexable(texture2d)(float,float,float,float) r2, r1.xyxx, t0, s0
sample_indexable(texture2d)(float,float,float,float) r1, r1.zwzz, t0, s0
add r0, r0, r2
add r0, r1, r0
mul o0, r0, l(0.200000003, 0.200000003, 0.200000003, 0.200000003)
ret
