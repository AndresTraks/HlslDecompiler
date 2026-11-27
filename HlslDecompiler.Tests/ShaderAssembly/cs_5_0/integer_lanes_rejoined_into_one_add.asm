cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[64], dynamicIndexed
dcl_resource_buffer (uint,uint,uint,uint) t0
dcl_resource_structured t1, 12
dcl_uav_structured u0, 12
dcl_input vThreadID.x
dcl_temps 7
dcl_thread_group 64, 1, 1
ishl r0.x, vThreadID.x, l(1)
ld_indexable(buffer)(uint,uint,uint,uint) r0.xy, r0.xx, t0.xy
imad r0.z, vThreadID.x, l(2), l(1)
ld_indexable(buffer)(uint,uint,uint,uint) r0.z, r0.z, t0.x
iadd r0.z, r0.z, l(-1)
umin r0.z, r0.z, l(12)
ishl r0.w, r0.x, l(1)
bfi r1.x, l(31), l(1), r0.x, l(1)
iadd r1.yz, r0.xy, l(0, -1, 1, 0)
mov r2.xyz, l(0, 0, 0, 0)
mov r3.xyz, l(0, 0, 0, 0)
mov r1.w, l(2)
mov r4.x, l(4)
loop
uge r2.w, r4.x, r0.z
breakc_nz r2.w
iadd r4.xy, r4.xx, l(2, 1, 0, 0)
ld_structured_indexable(structured_buffer, stride=12)(mixed,mixed,mixed,mixed) r4.yzw, r4.yyy, l(0), t1.xyz
ishl r2.w, r1.w, l(1)
iadd r2.w, r1.x, r2.w
ld_structured_indexable(structured_buffer, stride=12)(mixed,mixed,mixed,mixed) r5.xyz, r4.xxx, l(0), t1.xyz
iadd r3.w, r1.w, l(1)
udiv null, r5.w, r3.w, r0.x
ishl r5.w, r5.w, l(1)
iadd r5.w, r0.w, r5.w
mul r6.xyz, r5.xyz, cb0[r5.w].xxx
mad r6.xyz, r4.yzw, cb0[r2.w].xxx, r6.xyz
add r2.xyz, r2.xyz, r6.xyz
iadd r2.w, r1.w, r1.y
udiv null, r2.w, r2.w, r0.x
ishl r2.w, r2.w, l(1)
iadd r2.w, r1.x, r2.w
iadd r5.w, r0.x, r3.w
iadd r5.w, r5.w, l(-1)
udiv null, r5.w, r5.w, r0.x
ishl r5.w, r5.w, l(1)
iadd r5.w, r0.w, r5.w
mul r5.xyz, r5.xyz, cb0[r5.w].xxx
mad r4.yzw, r4.yzw, cb0[r2.w].xxx, r5.xyz
add r3.xyz, r3.xyz, r4.yzw
mov r1.w, r3.w
endloop
udiv null, r0.x, r1.z, r0.y
utof r0.x, r0.x
mad r0.xyz, r3.xyz, r0.xxx, r2.xyz
store_structured u0.xyz, vThreadID.xxx, l(0), r0.xyz
ret
