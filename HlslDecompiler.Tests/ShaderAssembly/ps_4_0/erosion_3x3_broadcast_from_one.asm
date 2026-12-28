ps_4_0
dcl_constantbuffer CB0[1], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v0.xy
dcl_output o0
dcl_temps 3
add r0.xy, v0.xy, -cb0[0].xy
sample r0, r0.xyxx, t0, s0
min r0.x, r0.x, l(1)
mad r1, cb0[0].xyxy, l(0, -1, 1, -1), v0.xyxy
sample r2, r1.xyxx, t0, s0
sample r1, r1.zwzz, t0, s0
min r0.x, r0.x, r2.x
min r0.x, r1.x, r0.x
mad r1, cb0[0].xyxy, l(-1, 0, 1, 0), v0.xyxy
sample r2, r1.xyxx, t0, s0
sample r1, r1.zwzz, t0, s0
min r0.x, r0.x, r2.x
sample r2, v0.xyxx, t0, s0
min r0.x, r0.x, r2.x
min r0.x, r1.x, r0.x
mad r1, cb0[0].xyxy, l(-1, 1, 0, 1), v0.xyxy
sample r2, r1.xyxx, t0, s0
sample r1, r1.zwzz, t0, s0
min r0.x, r0.x, r2.x
min r0.x, r1.x, r0.x
add r0.yz, v0.xy, cb0[0].xy
sample r1, r0.yzyy, t0, s0
min o0, r0.x, r1.x
ret
