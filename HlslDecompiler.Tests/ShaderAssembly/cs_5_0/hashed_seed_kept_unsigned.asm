cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[2], immediateIndexed
dcl_uav_structured u0, 32
dcl_input vThreadID.x
dcl_temps 5
dcl_thread_group 64, 1, 1
uge r0.x, vThreadID.x, cb0[1].x
if_nz r0.x
ret
endif
ld_structured_indexable(structured_buffer, stride=32)(mixed,mixed,mixed,mixed) r0, vThreadID.x, l(0), u0
ld_structured_indexable(structured_buffer, stride=32)(mixed,mixed,mixed,mixed) r1, vThreadID.x, l(16), u0
add r2.x, r0.w, -cb0[0].x
ge r0.w, l(0), r2.x
ushr r2.z, r1.w, l(16)
xor r2.z, r1.w, r2.z
imul null, r2.z, r2.z, l(2146121005)
ushr r2.w, r2.z, l(15)
xor r2.z, r2.w, r2.z
imul null, r2.z, r2.z, l(-2073254261)
ushr r2.w, r2.z, l(16)
xor r3.y, r2.w, r2.z
and r2.zw, r3.yy, l(0, 0, 1023, 255)
ubfe r3.z, l(10), l(10), r3.y
ushr r3.w, r3.y, l(20)
utof r4.xw, r2.zw
utof r4.yz, r3.zw
mul r4.xyz, r4.xyz, l(0.0009765625, 0.0009765625, 0.0009765625, 0)
mad r3.x, r4.w, l(0.00392156886), l(1)
movc r0.xyz, r0.www, r4.xyz, r0.xyz
movc r1.xyz, r0.www, l(0, 0, 0, 0), r1.xyz
mov r2.y, r1.w
movc r2.xy, r0.ww, r3.xy, r2.xy
mad r1.xyz, cb0[0].yzw, cb0[0].xxx, r1.xyz
mad r0.xyz, r1.xyz, cb0[0].xxx, r0.xyz
mov r0.w, r2.x
store_structured u0, vThreadID.x, l(0), r0
mov r1.w, r2.y
store_structured u0, vThreadID.x, l(16), r1
ret
