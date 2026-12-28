vs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[4], immediateIndexed
dcl_resource_structured t0, 80
dcl_input v0.xyz
dcl_input v1.xyz
dcl_input_sgv v2.x, instance_id
dcl_output_siv o0, position
dcl_output o1.xyz
dcl_output o2
dcl_temps 4
ld_structured_indexable(structured_buffer, stride=80)(mixed,mixed,mixed,mixed) r0, v2.x, l(48), t0
mov r1.xyz, v0.xyz
mov r1.w, l(1)
dp4 r0.w, r1, r0
ld_structured_indexable(structured_buffer, stride=80)(mixed,mixed,mixed,mixed) r2, v2.x, l(0), t0
dp4 r0.x, r1, r2
dp3 r2.x, v1.xyz, r2.xyz
ld_structured_indexable(structured_buffer, stride=80)(mixed,mixed,mixed,mixed) r3, v2.x, l(16), t0
dp4 r0.y, r1, r3
dp3 r2.y, v1.xyz, r3.xyz
ld_structured_indexable(structured_buffer, stride=80)(mixed,mixed,mixed,mixed) r3, v2.x, l(32), t0
dp4 r0.z, r1, r3
dp3 r2.z, v1.xyz, r3.xyz
dp4 o0.x, r0, cb0[0]
dp4 o0.y, r0, cb0[1]
dp4 o0.z, r0, cb0[2]
dp4 o0.w, r0, cb0[3]
dp3 r0.x, r2.xyz, r2.xyz
rsq r0.x, r0.x
mul o1.xyz, r0.xxx, r2.xyz
ld_structured_indexable(structured_buffer, stride=80)(mixed,mixed,mixed,mixed) o2, v2.x, l(64), t0
ret
