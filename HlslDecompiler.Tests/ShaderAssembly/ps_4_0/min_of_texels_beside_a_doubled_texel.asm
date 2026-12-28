ps_4_0
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps_siv linear noperspective v0.xy, position
dcl_output o0
dcl_temps 4
mov r0.zw, l(0, 0, 0, 0)
ftoi r1.xy, v0.xy
ishl r0.xy, r1.xy, l(1)
ld r1, r0, t0
min r0.z, r1.x, l(1)
iadd r1, r0.xyxy, l(0, 1, 1, 0)
iadd r2.xy, r0.xy, l(1, 1, 0, 0)
mov r3.xy, r1.zw
mov r3.zw, l(0, 0, 0, 0)
ld r3, r3, t0
min r0.x, r0.z, r3.x
mov r1.zw, l(0, 0, 0, 0)
ld r1, r1, t0
min r0.x, r0.x, r1.x
mov r2.zw, l(0, 0, 0, 0)
ld r1, r2, t0
min o0, r0.x, r1.x
ret
