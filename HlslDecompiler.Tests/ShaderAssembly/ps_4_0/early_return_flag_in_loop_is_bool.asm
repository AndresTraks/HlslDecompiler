ps_4_0
dcl_constantbuffer CB0[17], dynamicIndexed
dcl_input_ps linear v0.xy
dcl_output o0
dcl_temps 3
mov r0, l(0, 0, 0, 0)
mov r1.xy, l(0, 0, 0, 0)
loop
ige r1.z, r1.x, cb0[16].x
mov r1.y, l(0)
breakc_nz r1.z
ge r1.z, cb0[r1.x].w, v0.x
if_nz r1.z
mov r0, cb0[r1.x]
mov r1.y, l(-1)
break
endif
iadd r1.x, r1.x, l(1)
mov r1.xy, r1.xz
mov r0, l(0, 0, 0, 0)
endloop
movc r0, r1.y, r0, l(1, 0, 1, 1)
mov r1, l(0, 0, 0, 0)
mov r2.xy, l(0, 0, 0, 0)
loop
ige r2.z, r2.x, cb0[16].x
mov r2.y, l(0)
breakc_nz r2.z
ge r2.z, cb0[r2.x].w, v0.y
if_nz r2.z
mov r1, cb0[r2.x]
mov r2.y, l(-1)
break
endif
iadd r2.x, r2.x, l(1)
mov r2.xy, r2.xz
mov r1, l(0, 0, 0, 0)
endloop
movc r1, r2.y, r1, l(1, 0, 1, 1)
mul o0, r0, r1
ret
