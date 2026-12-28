ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v0.xy
dcl_output o0
dcl_temps 3
add r0.xy, v0.xy, -cb0[0].xy
sample_indexable(texture2d)(float,float,float,float) r0, r0.xyxx, t0, s0
mad r1, cb0[0].xyxy, l(0, -1, 1, -1), v0.xyxy
sample_indexable(texture2d)(float,float,float,float) r2, r1.xyxx, t0, s0
sample_indexable(texture2d)(float,float,float,float) r1, r1.zwzz, t0, s0
mul r2, r2, l(0.125, 0.125, 0.125, 0.125)
mad r0, r0, l(0.0625, 0.0625, 0.0625, 0.0625), r2
mad r0, r1, l(0.0625, 0.0625, 0.0625, 0.0625), r0
mad r1, cb0[0].xyxy, l(-1, 0, 1, 0), v0.xyxy
sample_indexable(texture2d)(float,float,float,float) r2, r1.xyxx, t0, s0
sample_indexable(texture2d)(float,float,float,float) r1, r1.zwzz, t0, s0
mad r0, r2, l(0.125, 0.125, 0.125, 0.125), r0
sample_indexable(texture2d)(float,float,float,float) r2, v0.xyxx, t0, s0
mad r0, r2, l(0.25, 0.25, 0.25, 0.25), r0
mad r0, r1, l(0.125, 0.125, 0.125, 0.125), r0
mad r1, cb0[0].xyxy, l(-1, 1, 0, 1), v0.xyxy
sample_indexable(texture2d)(float,float,float,float) r2, r1.xyxx, t0, s0
sample_indexable(texture2d)(float,float,float,float) r1, r1.zwzz, t0, s0
mad r0, r2, l(0.0625, 0.0625, 0.0625, 0.0625), r0
mad r0, r1, l(0.125, 0.125, 0.125, 0.125), r0
add r1.xy, v0.xy, cb0[0].xy
sample_indexable(texture2d)(float,float,float,float) r1, r1.xyxx, t0, s0
mad o0, r1, l(0.0625, 0.0625, 0.0625, 0.0625), r0
ret
