ps_4_0
dcl_constantbuffer CB0[3], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v0.xy
dcl_input_ps linear v1
dcl_output o0
dcl_temps 2
sample r0, v0.xyxx, t0, s0
mul r1, r0.xwyz, v1.xwyz
switch cb0[0].x
case l(0)
mov o0, r1.xzwy
ret
case l(1)
dp3 r1.x, r1.xzw, l(0.298999995, 0.587000012, 0.114000000, 0)
mov o0, r1.xxxy
ret
case l(2)
mul o0, r1.xzwy, cb0[1]
ret
case l(3)
mad r0.x, r0.w, v1.w, -cb0[2].x
lt r0.x, r0.x, l(0)
discard_nz r0.x
mov o0, r1.xzwy
ret
default
mad o0, r1.xzwy, l(-1, -1, -1, 1), l(1, 1, 1, 0)
ret
endswitch
ret
