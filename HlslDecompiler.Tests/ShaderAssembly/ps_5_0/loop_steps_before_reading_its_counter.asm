ps_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_buffer (uint,uint,uint,uint) t0
dcl_resource_buffer (float,float,float,float) t1
dcl_input_ps_siv linear noperspective v0.x, position
dcl_output o0.x
dcl_temps 1
ftou r0.x, v0.x
ld_indexable(buffer)(uint,uint,uint,uint) r0.x, r0.x, t0.x
mov r0.y, r0.x
mov r0.z, l(0)
loop
breakc_z r0.y
ushr r0.y, r0.y, l(1)
ld_indexable(buffer)(float,float,float,float) r0.w, r0.y, t1.x
add r0.z, r0.w, r0.z
endloop
mov o0.x, r0.z
ret
