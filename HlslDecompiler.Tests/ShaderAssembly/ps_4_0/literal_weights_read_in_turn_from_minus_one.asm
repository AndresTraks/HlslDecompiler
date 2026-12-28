ps_4_0
dcl_constantbuffer CB0[1], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v0.xy
dcl_output o0
dcl_temps 3
sample r0, v0.xyxx, t0, s0
mul r0, r0, l(0.400000006, 0.400000006, 0.400000006, 0.400000006)
mad r1, cb0[0].xyxy, l(-1, 0, 1, 0), v0.xyxy
sample r2, r1.xyxx, t0, s0
sample r1, r1.zwzz, t0, s0
mad r0, r2, l(0.0500000007, 0.0500000007, 0.0500000007, 0.0500000007), r0
mad r0, r1, l(0.300000012, 0.300000012, 0.300000012, 0.300000012), r0
mad r1, cb0[0].xyxy, l(2, 0, 3, 0), v0.xyxy
sample r2, r1.xyxx, t0, s0
sample r1, r1.zwzz, t0, s0
mad r0, r2, l(0.150000006, 0.150000006, 0.150000006, 0.150000006), r0
mad o0, r1, l(0.100000001, 0.100000001, 0.100000001, 0.100000001), r0
ret
