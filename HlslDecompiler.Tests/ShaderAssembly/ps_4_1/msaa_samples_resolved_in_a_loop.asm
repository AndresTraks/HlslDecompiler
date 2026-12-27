ps_4_1
dcl_globalFlags refactoringAllowed
dcl_resource_texture2dms(4) (float,float,float,float) t0
dcl_input_ps_siv linear noperspective v0.xy, position
dcl_output o0
dcl_temps 4
ftoi r0.xy, v0.xy
mov r0.zw, l(0, 0, 0, 0)
ldms r1, r0.xyww, t0, l(0)
max r2.x, r1.z, r1.y
max r2.x, r1.x, r2.x
add r2.x, r2.x, l(1)
div r1, r1, r2.x
ldms r2, r0.xyww, t0, l(1)
max r3.x, r2.z, r2.y
max r3.x, r2.x, r3.x
add r3.x, r3.x, l(1)
div r2, r2, r3.x
add r1, r1, r2
ldms r2, r0.xyww, t0, l(2)
ldms r0, r0, t0, l(3)
max r3.x, r2.z, r2.y
max r3.x, r2.x, r3.x
add r3.x, r3.x, l(1)
div r2, r2, r3.x
add r1, r1, r2
max r2.x, r0.z, r0.y
max r2.x, r0.x, r2.x
add r2.x, r2.x, l(1)
div r0, r0, r2.x
add r0, r0, r1
mul r0, r0, l(0.25, 0.25, 0.25, 0.25)
max r1.x, r0.z, r0.y
max r1.x, r0.x, r1.x
add r1.x, -r1.x, l(1)
div o0, r0, r1.x
ret
