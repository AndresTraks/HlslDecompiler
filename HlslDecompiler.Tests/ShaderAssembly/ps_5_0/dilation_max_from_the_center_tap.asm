ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v0.xy
dcl_output o0
dcl_temps 3
sample_indexable(texture2d)(float,float,float,float) r0, v0.xyxx, t0, s0
mad r1, cb0[0].xyxy, l(1, 0, 2, 0), v0.xyxy
sample_indexable(texture2d)(float,float,float,float) r2, r1.xyxx, t0, s0
sample_indexable(texture2d)(float,float,float,float) r1, r1.zwzz, t0, s0
max r0, r0, r2
max r0, r1, r0
mad r1, cb0[0].xyxy, l(3, 0, 4, 0), v0.xyxy
sample_indexable(texture2d)(float,float,float,float) r2, r1.xyxx, t0, s0
sample_indexable(texture2d)(float,float,float,float) r1, r1.zwzz, t0, s0
max r0, r0, r2
max o0, r1, r0
ret
