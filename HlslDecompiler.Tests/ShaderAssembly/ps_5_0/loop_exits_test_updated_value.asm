ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_resource_texture1d (float,float,float,float) t0
dcl_input_ps_siv linear noperspective v0.x, position
dcl_output o0
dcl_temps 3
mov r0.yzw, l(0, 0, 0, 0)
mov r1.x, cb0[0].x
mov r1.y, v0.x
mov r0.x, l(0)
loop
ld_indexable(texture1d)(float,float,float,float) r1.z, r0.z, t0.x
mad r1.z, r1.y, l(0.5), r1.z
iadd r1.w, r0.x, l(1)
lt r2.x, r1.z, cb0[0].y
if_nz r2.x
mov r1.y, r1.z
mov r0.x, r1.w
break
endif
ige r2.x, r1.w, r1.x
if_nz r2.x
mov r1.y, l(-1)
mov r0.x, r1.w
break
else
mov r1.y, r1.z
endif
mov r0.x, r1.w
endloop
mov o0.x, r1.y
itof o0.y, r0.x
mov o0.zw, l(0, 0, 0, 1)
ret
