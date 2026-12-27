vs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[4], immediateIndexed
dcl_resource_structured t0, 48
dcl_resource_structured t1, 4
dcl_input v0.xyz
dcl_input v1.x
dcl_input v2.x
dcl_output_siv o0, position
dcl_temps 6
mov r0.xyz, v0.xyz
mov r0.w, l(1)
mov r1.xyz, l(0, 0, 0, 0)
mov r2.x, l(0)
loop
uge r2.y, r2.x, v2.x
breakc_nz r2.y
iadd r2.y, r2.x, v1.x
ld_structured_indexable(structured_buffer, stride=4)(mixed,mixed,mixed,mixed) r2.y, r2.y, l(0), t1.x
ushr r2.z, r2.y, l(16)
utof r2.z, r2.z
mul r2.z, r2.z, l(0.0000152590219)
and r2.y, r2.y, l(65535)
ld_structured_indexable(structured_buffer, stride=48)(mixed,mixed,mixed,mixed) r3, r2.y, l(0), t0
ld_structured_indexable(structured_buffer, stride=48)(mixed,mixed,mixed,mixed) r4, r2.y, l(16), t0
ld_structured_indexable(structured_buffer, stride=48)(mixed,mixed,mixed,mixed) r5, r2.y, l(32), t0
dp4 r3.x, r0, r3
dp4 r3.y, r0, r4
dp4 r3.z, r0, r5
mad r1.xyz, r3.xyz, r2.zzz, r1.xyz
iadd r2.x, r2.x, l(1)
endloop
mov r1.w, l(1)
dp4 o0.x, r1, cb0[0]
dp4 o0.y, r1, cb0[1]
dp4 o0.z, r1, cb0[2]
dp4 o0.w, r1, cb0[3]
ret
