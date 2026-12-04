vs_5_0
dcl_globalFlags refactoringAllowed
dcl_uav_structured u0, 4
dcl_uav_structured u1, 8
dcl_input v0
dcl_output o0.x
dcl_output o0.yz
dcl_output_siv o1, position
dcl_temps 2
imm_atomic_consume r0.x, u0
imm_atomic_consume r1.x, u1
ld_structured_indexable(structured_buffer, stride=8)(mixed,mixed,mixed,mixed) r0.y, r1.x, l(0), u1.x
mov o0.y, r0.y
ld_structured_indexable(structured_buffer, stride=4)(mixed,mixed,mixed,mixed) o0.x, r0.x, l(0), u0.x
ld_structured_indexable(structured_buffer, stride=8)(mixed,mixed,mixed,mixed) o0.z, r1.x, l(4), u1.x
mov o1, v0
ret
