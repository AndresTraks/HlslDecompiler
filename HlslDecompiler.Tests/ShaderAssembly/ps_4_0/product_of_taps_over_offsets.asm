ps_4_0
dcl_constantbuffer CB0[5], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v0.xy
dcl_output o0
dcl_temps 2
add r0.xy, v0.xy, cb0[0].xy
sample r0, r0.xyxx, t0, s0
add r1.xy, v0.xy, cb0[1].xy
sample r1, r1.xyxx, t0, s0
mul r0, r0, r1
add r1.xy, v0.xy, cb0[2].xy
sample r1, r1.xyxx, t0, s0
mul r0, r0, r1
add r1.xy, v0.xy, cb0[3].xy
sample r1, r1.xyxx, t0, s0
mul r0, r0, r1
add r1.xy, v0.xy, cb0[4].xy
sample r1, r1.xyxx, t0, s0
mul o0, r0, r1
ret
