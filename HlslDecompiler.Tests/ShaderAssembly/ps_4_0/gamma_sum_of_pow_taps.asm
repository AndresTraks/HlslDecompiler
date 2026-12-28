ps_4_0
dcl_constantbuffer CB0[1], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v0.xy
dcl_output o0
dcl_temps 3
mad r0, cb0[0].xyxy, l(-2, 0, -1, 0), v0.xyxy
sample r1, r0.xyxx, t0, s0
sample r0, r0.zwzz, t0, s0
log r0, |r0|
mul r0, r0, l(2.20000005, 2.20000005, 2.20000005, 2.20000005)
exp r0, r0
log r1, |r1|
mul r1, r1, l(2.20000005, 2.20000005, 2.20000005, 2.20000005)
exp r1, r1
add r0, r0, r1
sample r1, v0.xyxx, t0, s0
log r1, |r1|
mul r1, r1, l(2.20000005, 2.20000005, 2.20000005, 2.20000005)
exp r1, r1
add r0, r0, r1
mad r1, cb0[0].xyxy, l(1, 0, 2, 0), v0.xyxy
sample r2, r1.xyxx, t0, s0
sample r1, r1.zwzz, t0, s0
log r1, |r1|
mul r1, r1, l(2.20000005, 2.20000005, 2.20000005, 2.20000005)
exp r1, r1
log r2, |r2|
mul r2, r2, l(2.20000005, 2.20000005, 2.20000005, 2.20000005)
exp r2, r2
add r0, r0, r2
add r0, r1, r0
mul o0, r0, l(0.200000003, 0.200000003, 0.200000003, 0.200000003)
ret
