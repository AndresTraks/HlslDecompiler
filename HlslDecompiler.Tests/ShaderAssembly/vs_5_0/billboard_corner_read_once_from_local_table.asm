vs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[6], immediateIndexed
dcl_resource_structured t0, 32
dcl_input_sgv v0.x, vertex_id
dcl_output_siv o0, position
dcl_output o1.xy
dcl_output o2
dcl_temps 3
dcl_indexableTemp x0[6], 4
mov x0[0].xy, l(-1, -1, 0, 0)
mov x0[1].xy, l(1, -1, 0, 0)
mov x0[2].xy, l(-1, 1, 0, 0)
mov x0[3].xy, l(-1, 1, 0, 0)
mov x0[4].xy, l(1, -1, 0, 0)
mov x0[5].xy, l(1, 1, 0, 0)
udiv r0.x, r1.x, v0.x, l(6)
mov r0.yz, x0[r1.x].xy
mul r1.xyz, r0.zzz, cb0[5].xyz
mad r1.xyz, cb0[4].xyz, r0.yyy, r1.xyz
mad o1.xy, r0.yz, l(0.5, 0.5, 0, 0), l(0.5, 0.5, 0, 0)
ld_structured_indexable(structured_buffer, stride=32)(mixed,mixed,mixed,mixed) r2, r0.x, l(0), t0
ld_structured_indexable(structured_buffer, stride=32)(mixed,mixed,mixed,mixed) o2, r0.x, l(16), t0
mad r0.xyz, r1.xyz, r2.www, r2.xyz
mov r0.w, l(1)
dp4 o0.x, r0, cb0[0]
dp4 o0.y, r0, cb0[1]
dp4 o0.z, r0, cb0[2]
dp4 o0.w, r0, cb0[3]
ret
