ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[5], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v1.xy
dcl_output o0
dcl_temps 3
mad r0, cb0[0].xyxy, l(0, -3, 0, -1), v1.xyxy
sample_indexable(texture2d)(float,float,float,float) r1, r0.zwzz, t0, s0
sample_indexable(texture2d)(float,float,float,float) r0, r0.xyxx, t0, s0
mul r1, r1, cb0[2].x
mad r0, r0, cb0[1].x, r1
mad r1, cb0[0].xyxy, l(0, 1, 0, 3), v1.xyxy
sample_indexable(texture2d)(float,float,float,float) r2, r1.xyxx, t0, s0
sample_indexable(texture2d)(float,float,float,float) r1, r1.zwzz, t0, s0
mad r0, r2, cb0[3].x, r0
mad o0, r1, cb0[4].x, r0
ret
