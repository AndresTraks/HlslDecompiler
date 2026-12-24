cs_5_1
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_constantbuffer CB8[7], dynamicIndexed
dcl_constantbuffer CB9[7], dynamicIndexed
dcl_constantbuffer CB10[7], dynamicIndexed
dcl_constantbuffer CB11[7], dynamicIndexed
dcl_constantbuffer CB12[7], dynamicIndexed
dcl_constantbuffer CB13[7], dynamicIndexed
dcl_constantbuffer CB14[7], dynamicIndexed
dcl_constantbuffer CB15[7], dynamicIndexed
dcl_resource_structured t0, 12
dcl_uav_structured u0, 16
dcl_input vThreadID.x
dcl_temps 3
dcl_thread_group 64, 1, 1
ld_structured r0.xyz, vThreadID.xxx, l(0), t0.xyz
mov r0.w, cb0[0].x
mul r1.xyz, r0.xyz, cb[r0.w + 8][6].yyy
mov r1.w, l(1)
dp4 r2.x, r1, cb[r0.w + 8][0]
dp4 r2.y, r1, cb[r0.w + 8][1]
dp4 r2.z, r1, cb[r0.w + 8][2]
dp4 r2.w, r1, cb[r0.w + 8][3]
and r0.x, l(0x00000001), cb[r0.w + 8][6].x
movc r0, r0.x, cb[r0.w + 8][5], cb[r0.w + 8][4]
mad r0, r2, r0, cb15[4]
store_structured u0, vThreadID.x, l(0), r0
ret
