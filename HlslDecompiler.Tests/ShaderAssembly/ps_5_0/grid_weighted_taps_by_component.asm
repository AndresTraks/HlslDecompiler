ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[4], immediateIndexed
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
mul r2, r2, cb0[1].y
mad r0, r0, cb0[1].x, r2
mad r0, r1, cb0[1].z, r0
mad r1, cb0[0].xyxy, l(-1, 0, 1, 0), v0.xyxy
sample_indexable(texture2d)(float,float,float,float) r2, r1.xyxx, t0, s0
sample_indexable(texture2d)(float,float,float,float) r1, r1.zwzz, t0, s0
mad r0, r2, cb0[2].x, r0
sample_indexable(texture2d)(float,float,float,float) r2, v0.xyxx, t0, s0
mad r0, r2, cb0[2].y, r0
mad r0, r1, cb0[2].z, r0
mad r1, cb0[0].xyxy, l(-1, 1, 0, 1), v0.xyxy
sample_indexable(texture2d)(float,float,float,float) r2, r1.xyxx, t0, s0
sample_indexable(texture2d)(float,float,float,float) r1, r1.zwzz, t0, s0
mad r0, r2, cb0[3].x, r0
mad r0, r1, cb0[3].y, r0
add r1.xy, v0.xy, cb0[0].xy
sample_indexable(texture2d)(float,float,float,float) r1, r1.xyxx, t0, s0
mad o0, r1, cb0[3].z, r0
ret
