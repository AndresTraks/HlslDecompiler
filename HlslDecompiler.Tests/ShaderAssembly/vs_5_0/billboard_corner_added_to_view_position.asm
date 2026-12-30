vs_5_0
dcl_globalFlags refactoringAllowed
dcl_immediateConstantBuffer { { -1, -1, 0, 0 }, { -1, 1, 0, 0 }, { 1, 1, 0, 0 }, { -1, -1, 0, 0 }, { 1, 1, 0, 0 }, { 1, -1, 0, 0 } }
dcl_constantbuffer CB0[8], immediateIndexed
dcl_resource_structured t0, 16
dcl_input_sgv v0.x, vertex_id
dcl_output_siv o0, position
dcl_output o1.xy
dcl_temps 3
mov r0.zw, l(0, 0, 0, 1)
udiv r1.x, r2.x, v0.x, l(6)
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r1, r1.x, l(0), t0
mul r0.xy, r1.ww, icb[r2.x].xy
mad o1.xy, icb[r2.x].xy, l(0.5, 0.5, 0, 0), l(0.5, 0.5, 0, 0)
mov r1.w, l(1)
dp4 r2.x, r1, cb0[0]
dp4 r2.y, r1, cb0[1]
dp4 r2.z, r1, cb0[2]
add r0.xyz, r0.xyz, r2.xyz
dp4 o0.x, r0, cb0[4]
dp4 o0.y, r0, cb0[5]
dp4 o0.z, r0, cb0[6]
dp4 o0.w, r0, cb0[7]
ret
