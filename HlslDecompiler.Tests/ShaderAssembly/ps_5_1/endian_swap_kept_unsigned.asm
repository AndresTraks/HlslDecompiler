ps_5_1
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB1[1], immediateIndexed
dcl_resource_texture2d (uint,uint,uint,uint) t0
dcl_resource_texture2d (uint,uint,uint,uint) t1
dcl_resource_texture2d (uint,uint,uint,uint) t2
dcl_resource_texture2d (uint,uint,uint,uint) t3
dcl_resource_texture2d (uint,uint,uint,uint) t4
dcl_resource_texture2d (uint,uint,uint,uint) t5
dcl_resource_texture2d (uint,uint,uint,uint) t6
dcl_resource_texture2d (uint,uint,uint,uint) t7
dcl_resource_texture2d (uint,uint,uint,uint) t8
dcl_resource_texture2d (uint,uint,uint,uint) t9
dcl_resource_texture2d (uint,uint,uint,uint) t10
dcl_resource_texture2d (uint,uint,uint,uint) t11
dcl_resource_texture2d (uint,uint,uint,uint) t12
dcl_resource_texture2d (uint,uint,uint,uint) t13
dcl_resource_texture2d (uint,uint,uint,uint) t14
dcl_resource_texture2d (uint,uint,uint,uint) t15
dcl_input_ps_siv linear noperspective v0.xy, position
dcl_output o0
dcl_temps 2
ftoi r0.xy, v0.xy
mov r0.zw, l(0, 0, 0, 0)
mov r1.x, cb1[0].x
ld r0, r0, t[r1.x + 0]
ieq r1.xy, cb1[0].yy, l(1, 2, 0, 0)
if_nz r1.x
ishl r1.z, r0.x, l(8)
ushr r1.w, r0.x, l(8)
and r1.zw, r1.zw, l(0, 0, -16711936, 16711935)
iadd r0.x, r1.w, r1.z
endif
if_nz r1.y
ushr r1.z, r0.x, l(16)
bfi o0.x, l(16), l(16), r0.x, r1.z
else
mov o0.x, r0.x
endif
if_nz r1.x
ishl r0.x, r0.y, l(8)
and r0.x, r0.x, l(-16711936)
ushr r1.z, r0.y, l(8)
and r1.z, r1.z, l(16711935)
iadd r0.y, r0.x, r1.z
endif
if_nz r1.y
ushr r0.x, r0.y, l(16)
bfi o0.y, l(16), l(16), r0.y, r0.x
else
mov o0.y, r0.y
endif
if_nz r1.x
ishl r0.x, r0.z, l(8)
ushr r0.y, r0.z, l(8)
and r0.xy, r0.xy, l(-16711936, 16711935, 0, 0)
iadd r0.z, r0.y, r0.x
endif
if_nz r1.y
ushr r0.x, r0.z, l(16)
bfi o0.z, l(16), l(16), r0.z, r0.x
else
mov o0.z, r0.z
endif
if_nz r1.x
ishl r0.x, r0.w, l(8)
ushr r0.y, r0.w, l(8)
and r0.xy, r0.xy, l(-16711936, 16711935, 0, 0)
iadd r0.w, r0.y, r0.x
endif
if_nz r1.y
ushr r0.x, r0.w, l(16)
bfi o0.w, l(16), l(16), r0.w, r0.x
else
mov o0.w, r0.w
endif
ret
