ps_5_0
dcl_globalFlags refactoringAllowed
dcl_input_ps linear v0
dcl_input_ps constant v1.x
dcl_output o0
dcl_temps 1
switch v1.x
case l(0)
call label0
break
case l(1)
call label1
break
default
call label2
break
endswitch
mov o0, r0
ret
label label0
add r0, v0, v0
ret
label label1
mov r0, v0.wzyx
ret
label label2
add r0, -v0, l(1, 1, 1, 1)
ret
