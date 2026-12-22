cs_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_texture1d (float,float,float,float) t0
dcl_uav_typed_texture1d (float,float,float,float) u0
dcl_input vThreadID.x
dcl_temps 4
dcl_thread_group 8, 1, 1
mov r0.yzw, l(0, 0, 0, 0)
mov r1.zw, l(0, 0, 0, 1)
mov r2, l(0, 0, 0, 0)
mov r1.x, l(0)
mov r3.x, l(0)
loop
ige r3.y, r3.x, l(64)
breakc_nz r3.y
ftoi r0.x, r1.x
ld_indexable(texture1d)(float,float,float,float) r0.x, r0.x, t0.x
lt r3.y, r0.x, l(0.5)
if_nz r3.y
itof r1.y, r3.x
mov r2, r1
break
endif
add r1.x, r0.x, r1.x
iadd r3.x, r3.x, l(1)
mov r2, l(0, 0, 0, 0)
endloop
store_uav_typed u0, vThreadID.x, r2
ret
