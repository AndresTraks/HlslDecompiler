ps_5_0
dcl_globalFlags refactoringAllowed
dcl_input_ps linear v0
dcl_input_ps constant v1.xy
dcl_output o0
dcl_temps 3
switch v1.x
case l(0)
call label0
break
default
call label1
break
endswitch
mov o0, r0
retc_nz r2.x
mov o0, r1
ret
label label0
if_nz v1.y
mov r0, v0.x
mov r2.x, l(NaN)
ret
endif
add r1, v0, v0
mov r2.x, l(0)
ret
label label1
add r1, -v0, l(1, 1, 1, 1)
mov r2.x, l(0)
ret
