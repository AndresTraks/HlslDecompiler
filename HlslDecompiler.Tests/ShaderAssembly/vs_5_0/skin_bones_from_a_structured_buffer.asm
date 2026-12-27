vs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[4], immediateIndexed
dcl_resource_structured t0, 64
dcl_input v0.xyz
dcl_input v1
dcl_input v2
dcl_output_siv o0, position
dcl_temps 4
ld_structured_indexable(structured_buffer, stride=64)(mixed,mixed,mixed,mixed) r0, v1.y, l(0), t0
mov r1.xyz, v0.xyz
mov r1.w, l(1)
dp4 r0.x, r1, r0
ld_structured_indexable(structured_buffer, stride=64)(mixed,mixed,mixed,mixed) r2, v1.y, l(16), t0
dp4 r0.y, r1, r2
ld_structured_indexable(structured_buffer, stride=64)(mixed,mixed,mixed,mixed) r2, v1.y, l(32), t0
dp4 r0.z, r1, r2
ld_structured_indexable(structured_buffer, stride=64)(mixed,mixed,mixed,mixed) r2, v1.y, l(48), t0
dp4 r0.w, r1, r2
mul r0, r0, v2.y
ld_structured_indexable(structured_buffer, stride=64)(mixed,mixed,mixed,mixed) r2, v1.x, l(0), t0
dp4 r2.x, r1, r2
ld_structured_indexable(structured_buffer, stride=64)(mixed,mixed,mixed,mixed) r3, v1.x, l(16), t0
dp4 r2.y, r1, r3
ld_structured_indexable(structured_buffer, stride=64)(mixed,mixed,mixed,mixed) r3, v1.x, l(32), t0
dp4 r2.z, r1, r3
ld_structured_indexable(structured_buffer, stride=64)(mixed,mixed,mixed,mixed) r3, v1.x, l(48), t0
dp4 r2.w, r1, r3
mad r0, r2, v2.x, r0
ld_structured_indexable(structured_buffer, stride=64)(mixed,mixed,mixed,mixed) r2, v1.z, l(0), t0
dp4 r2.x, r1, r2
ld_structured_indexable(structured_buffer, stride=64)(mixed,mixed,mixed,mixed) r3, v1.z, l(16), t0
dp4 r2.y, r1, r3
ld_structured_indexable(structured_buffer, stride=64)(mixed,mixed,mixed,mixed) r3, v1.z, l(32), t0
dp4 r2.z, r1, r3
ld_structured_indexable(structured_buffer, stride=64)(mixed,mixed,mixed,mixed) r3, v1.z, l(48), t0
dp4 r2.w, r1, r3
mad r0, r2, v2.z, r0
ld_structured_indexable(structured_buffer, stride=64)(mixed,mixed,mixed,mixed) r2, v1.w, l(0), t0
dp4 r2.x, r1, r2
ld_structured_indexable(structured_buffer, stride=64)(mixed,mixed,mixed,mixed) r3, v1.w, l(16), t0
dp4 r2.y, r1, r3
ld_structured_indexable(structured_buffer, stride=64)(mixed,mixed,mixed,mixed) r3, v1.w, l(32), t0
dp4 r2.z, r1, r3
ld_structured_indexable(structured_buffer, stride=64)(mixed,mixed,mixed,mixed) r3, v1.w, l(48), t0
dp4 r2.w, r1, r3
mad r0, r2, v2.w, r0
dp4 o0.x, r0, cb0[0]
dp4 o0.y, r0, cb0[1]
dp4 o0.z, r0, cb0[2]
dp4 o0.w, r0, cb0[3]
ret
