ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v0.xy
dcl_output o0
dcl_temps 5
mad r0, cb0[0].xyxy, l(1, 0, 2, 0), v0.xyxy
sample_indexable(texture2d)(float,float,float,float) r1, r0.xyxx, t0, s0
sample_indexable(texture2d)(float,float,float,float) r0, r0.zwzz, t0, s0
mad r2, -cb0[0].xyxy, l(1, 0, 2, 0), v0.xyxy
sample_indexable(texture2d)(float,float,float,float) r3, r2.xyxx, t0, s0
sample_indexable(texture2d)(float,float,float,float) r2, r2.zwzz, t0, s0
add r0, r0, r2
add r1, r1, r3
mul r1, r1, l(0.194594607, 0.194594607, 0.194594607, 0.194594607)
sample_indexable(texture2d)(float,float,float,float) r2, v0.xyxx, t0, s0
mad r1, r2, l(0.227026999, 0.227026999, 0.227026999, 0.227026999), r1
mad r0, r0, l(0.121621601, 0.121621601, 0.121621601, 0.121621601), r1
mad r1, cb0[0].xyxy, l(3, 0, 4, 0), v0.xyxy
sample_indexable(texture2d)(float,float,float,float) r2, r1.xyxx, t0, s0
sample_indexable(texture2d)(float,float,float,float) r1, r1.zwzz, t0, s0
mad r3, -cb0[0].xyxy, l(3, 0, 4, 0), v0.xyxy
sample_indexable(texture2d)(float,float,float,float) r4, r3.xyxx, t0, s0
sample_indexable(texture2d)(float,float,float,float) r3, r3.zwzz, t0, s0
add r1, r1, r3
add r2, r2, r4
mad r0, r2, l(0.0540539995, 0.0540539995, 0.0540539995, 0.0540539995), r0
mad o0, r1, l(0.0162160005, 0.0162160005, 0.0162160005, 0.0162160005), r0
ret
