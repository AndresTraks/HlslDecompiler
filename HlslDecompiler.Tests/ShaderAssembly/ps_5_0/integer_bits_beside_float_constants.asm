ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_output o0
dcl_temps 2
switch cb0[0].x
case l(0)
mov r0.xy, l(1065353216, 0, 0, 0)
mov r1.xy, l(1065353216, 1065353216, 0, 0)
break
case l(32)
add r1.xy, cb0[0].yy, l(1, 3, 0, 0)
mul r0.xy, cb0[0].yy, l(1, 2, 0, 0)
break
default
mov r0.xy, l(0, 0, 0, 0)
mov r1.xy, l(0, 1, 0, 0)
break
endswitch
mov o0.w, r1.y
ilt r1.y, l(10), cb0[0].x
add r0.zw, r0.xy, l(0, 0, 0.100000001, 0.100000001)
movc o0.xy, r1.yy, r0.zy, r0.xw
mov r0.x, r1.x
mov r0.y, l(0)
loop
uge r0.z, r0.y, l(3)
breakc_nz r0.z
mad r0.x, cb0[0].y, l(0.0009765625), r0.x
iadd r0.y, r0.y, l(1)
endloop
mov o0.z, r0.x
ret
