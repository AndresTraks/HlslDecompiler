ps_4_0
dcl_constantbuffer CB0[1], immediateIndexed
dcl_input_ps linear v0.xy
dcl_input_ps linear v1.xyw
dcl_output o0
dcl_temps 3
add r0.x, v1.w, l(1)
log r0.x, r0.x
mul r0.y, v0.x, cb0[0].x
mul r0.xz, r0.xy, l(0.301030010, 0, 0.0174532924, 0)
mad r0.y, -r0.y, l(0.0174532924), v0.y
sincos r1.x, r2.x, r0.z
mov r2.y, r1.x
mul o0.xy, r0.xx, r2.xy
log r0.x, v1.x
mul r0.x, r0.x, v1.y
mul o0.zw, r0.yx, l(0, 0, 57.2957802, 0.301030010)
ret
