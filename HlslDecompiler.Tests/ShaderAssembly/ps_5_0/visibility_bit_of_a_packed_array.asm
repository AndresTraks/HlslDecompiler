ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[8], dynamicIndexed
dcl_resource_texture2d (uint,uint,uint,uint) t0
dcl_input_ps_siv linear noperspective v0.xy, position
dcl_output o0
dcl_temps 3
ftoi r0.xy, v0.xy
mov r0.zw, l(0, 0, 0, 0)
ld_indexable(texture2d)(uint,uint,uint,uint) r0.x, r0.x, t0.x
ushr r0.y, r0.x, l(7)
ubfe r0.z, l(2), l(5), r0.x
ineg r0.w, r0.z
ult r1.xyz, r0.zzz, l(1, 2, 3, 0)
iadd r0.z, r0.z, l(-3)
movc r2.z, r1.y, l(0), r0.z
and r2.y, r0.w, r1.y
ieq r2.w, r1.z, l(0)
mov r2.x, r1.x
and r1, r2, cb0[r0.y]
or r0.yz, r1.yw, r1.xz
or r0.y, r0.z, r0.y
ushr r0.x, r0.y, r0.x
and r0.x, r0.x, l(1)
movc o0, r0.x, l(1, 1, 1, 1), l(0.200000003, 0.200000003, 0.200000003, 1)
ret
