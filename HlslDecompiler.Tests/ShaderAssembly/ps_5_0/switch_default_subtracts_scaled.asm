ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[9], dynamicIndexed
dcl_input_ps linear v0.x
dcl_output o0
dcl_temps 2
mov r0, l(0, 0, 0, 0)
mov r1.x, l(0)
loop
ige r1.y, r1.x, cb0[0].y
breakc_nz r1.y
iadd r1.y, r1.x, cb0[0].x
and r1.y, r1.y, l(3)
switch r1.y
case l(0)
add r0, r0, cb0[r1.x + 1]
break
case l(1)
mul r0, r0, cb0[r1.x + 1]
break
case l(2)
max r0, r0, cb0[r1.x + 1]
break
default
mad r0, -cb0[r1.x + 1], v0.x, r0
break
endswitch
iadd r1.x, r1.x, l(1)
endloop
mov o0, r0
ret
