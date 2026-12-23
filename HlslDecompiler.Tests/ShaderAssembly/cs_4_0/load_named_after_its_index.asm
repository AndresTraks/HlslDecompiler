cs_4_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_uav_structured u0, 16
dcl_input vThreadID.x
dcl_temps 4
dcl_thread_group 32, 1, 1
ishl r0.x, vThreadID.x, l(1)
ld_structured r1.xyz, r0.xxx, l(0), u0.xyz
iadd r0.y, r0.x, l(1)
ld_structured r2.xyz, r0.yyy, l(0), u0.xyz
mul r2.xyz, r2.xyz, cb0[0].yyy
mad r2.w, -cb0[0].x, l(9.80000019), r2.y
mad r1.xzw, r2.wxz, cb0[0].xxx, r1.yxz
lt r0.z, r1.x, l(0)
mov r3.x, -r1.x
mul r3.y, r2.w, l(-0.5)
mov r1.y, r2.w
movc r1.xy, r0.zz, r3.xy, r1.xy
store_structured u0.xyz, r0.xxx, l(0), r1.zxw
mov r2.y, r1.y
store_structured u0.xyz, r0.yyy, l(0), r2.xyz
ret
