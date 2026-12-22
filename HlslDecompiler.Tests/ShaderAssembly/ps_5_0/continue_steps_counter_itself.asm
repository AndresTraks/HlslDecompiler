ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_resource_texture1d (float,float,float,float) t0
dcl_output o0
dcl_temps 3
mov r0.yzw, l(0, 0, 0, 0)
mov r1.xy, l(0, 0, 0, 0)
mov r0.x, l(0)
loop
ige r1.z, r0.x, cb0[0].x
breakc_nz r1.z
ld_indexable(texture1d)(float,float,float,float) r1.z, r0.z, t0.x
lt r1.w, r1.z, cb0[0].y
if_nz r1.w
add r1.w, r1.y, l(1)
iadd r2.x, r0.x, l(1)
mov r1.y, r1.w
mov r0.x, r2.x
continue
endif
add r1.x, r1.z, r1.x
lt r1.z, l(10), r1.x
if_nz r1.z
mov r1.x, l(10)
break
endif
iadd r0.x, r0.x, l(1)
endloop
mov o0.xy, r1.xy
mov o0.zw, l(0, 0, 0, 1)
ret
