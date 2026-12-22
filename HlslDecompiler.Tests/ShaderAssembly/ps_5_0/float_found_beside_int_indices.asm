ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_resource_texture1d (float,float,float,float) t0
dcl_output o0
dcl_temps 4
mov r0.yzw, l(0, 0, 0, 0)
mov r1, l(0, -1, -1, 0)
loop
ige r2.x, r1.w, cb0[0].x
breakc_nz r2.x
mov r2.xyz, r1.xyz
mov r2.w, l(0)
loop
ige r3.x, r2.w, cb0[0].y
breakc_nz r3.x
imad r0.x, r1.w, cb0[0].y, r2.w
ld_indexable(texture1d)(float,float,float,float) r0.x, r0.x, t0.x
lt r3.x, cb0[0].z, r0.x
if_nz r3.x
mov r2.y, r1.w
mov r2.x, r0.x
mov r2.yz, r2.yw
break
endif
iadd r2.w, r2.w, l(1)
endloop
ige r0.x, r2.y, l(0)
if_nz r0.x
mov r1.xyz, r2.xyz
break
endif
iadd r1.w, r1.w, l(1)
mov r1.xyz, r2.xyz
endloop
itof o0.yz, r1.yz
mov o0.w, l(1)
mov o0.x, r1.x
ret
