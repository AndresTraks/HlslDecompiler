ps_4_0
dcl_constantbuffer CB0[1], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v0.xy
dcl_output o0
dcl_temps 2
sample r0, v0.xyxx, t0, s0
add r1.x, r0.w, -cb0[0].x
mul o0, r0, cb0[0].y
lt r0.x, r1.x, l(0)
discard_nz r0.x
ret
