gs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[5], immediateIndexed
dcl_input v[3][0].xyz
dcl_input v[3][1].xyz
dcl_input v[3][2].xy
dcl_temps 5
dcl_inputprimitive triangle
dcl_stream m0
dcl_outputtopology trianglestrip
dcl_output_siv o0, position
dcl_output o1.xy
dcl_output o1.z
dcl_maxout 12
mov r0.xyz, v[0][0].xyz
mov r0.w, l(1)
dp4 r1.x, r0, cb0[0]
mov o0.x, r1.x
dp4 r1.x, r0, cb0[1]
mov o0.y, r1.x
dp4 r1.x, r0, cb0[2]
dp4 r0.x, r0, cb0[3]
mov o0.z, r1.x
mov o0.w, r0.x
mov o1.xy, v[0][2].xy
mov o1.z, l(0)
emit_stream m0
mov r0.xyz, v[1][0].xyz
mov r0.w, l(1)
dp4 r1.x, r0, cb0[0]
mov o0.x, r1.x
dp4 r1.x, r0, cb0[1]
mov o0.y, r1.x
dp4 r1.x, r0, cb0[2]
dp4 r0.x, r0, cb0[3]
mov o0.z, r1.x
mov o0.w, r0.x
mov o1.xy, v[1][2].xy
mov o1.z, l(0)
emit_stream m0
mov r0.xyz, v[2][0].xyz
mov r0.w, l(1)
dp4 r1.x, r0, cb0[0]
mov o0.x, r1.x
dp4 r1.x, r0, cb0[1]
mov o0.y, r1.x
dp4 r1.x, r0, cb0[2]
dp4 r0.x, r0, cb0[3]
mov o0.z, r1.x
mov o0.w, r0.x
mov o1.xy, v[2][2].xy
mov o1.z, l(0)
emit_stream m0
cut_stream m0
mul r0.xyz, cb0[4].xxx, v[0][1].xyz
mad r1.xyz, r0.xyz, l(0.25, 0.25, 0.25, 0), v[0][0].xyz
mov r1.w, l(1)
dp4 r0.w, r1, cb0[0]
mov o0.x, r0.w
dp4 r0.w, r1, cb0[1]
mov o0.y, r0.w
dp4 r0.w, r1, cb0[2]
dp4 r1.x, r1, cb0[3]
mov o0.z, r0.w
mov o0.w, r1.x
mov o1.xy, v[0][2].xy
mov o1.z, l(0.25)
emit_stream m0
mul r1.xyz, cb0[4].xxx, v[1][1].xyz
mad r2.xyz, r1.xyz, l(0.25, 0.25, 0.25, 0), v[1][0].xyz
mov r2.w, l(1)
dp4 r0.w, r2, cb0[0]
mov o0.x, r0.w
dp4 r0.w, r2, cb0[1]
mov o0.y, r0.w
dp4 r0.w, r2, cb0[2]
dp4 r1.w, r2, cb0[3]
mov o0.z, r0.w
mov o0.w, r1.w
mov o1.xy, v[1][2].xy
mov o1.z, l(0.25)
emit_stream m0
mul r2.xyz, cb0[4].xxx, v[2][1].xyz
mad r3.xyz, r2.xyz, l(0.25, 0.25, 0.25, 0), v[2][0].xyz
mov r3.w, l(1)
dp4 r0.w, r3, cb0[0]
mov o0.x, r0.w
dp4 r0.w, r3, cb0[1]
mov o0.y, r0.w
dp4 r0.w, r3, cb0[2]
dp4 r1.w, r3, cb0[3]
mov o0.z, r0.w
mov o0.w, r1.w
mov o1.xy, v[2][2].xy
mov o1.z, l(0.25)
emit_stream m0
cut_stream m0
mad r3.xyz, r0.xyz, l(0.5, 0.5, 0.5, 0), v[0][0].xyz
mad r0.xyz, r0.xyz, l(0.75, 0.75, 0.75, 0), v[0][0].xyz
mov r3.w, l(1)
dp4 r1.w, r3, cb0[0]
mov o0.x, r1.w
dp4 r1.w, r3, cb0[1]
mov o0.y, r1.w
dp4 r1.w, r3, cb0[2]
dp4 r2.w, r3, cb0[3]
mov o0.z, r1.w
mov o0.w, r2.w
mov o1.xy, v[0][2].xy
mov o1.z, l(0.5)
emit_stream m0
mad r3.xyz, r1.xyz, l(0.5, 0.5, 0.5, 0), v[1][0].xyz
mad r1.xyz, r1.xyz, l(0.75, 0.75, 0.75, 0), v[1][0].xyz
mov r3.w, l(1)
dp4 r2.w, r3, cb0[0]
mov o0.x, r2.w
dp4 r2.w, r3, cb0[1]
mov o0.y, r2.w
dp4 r2.w, r3, cb0[2]
dp4 r3.x, r3, cb0[3]
mov o0.z, r2.w
mov o0.w, r3.x
mov o1.xy, v[1][2].xy
mov o1.z, l(0.5)
emit_stream m0
mad r3.xyz, r2.xyz, l(0.5, 0.5, 0.5, 0), v[2][0].xyz
mad r2.xyz, r2.xyz, l(0.75, 0.75, 0.75, 0), v[2][0].xyz
mov r3.w, l(1)
dp4 r4.x, r3, cb0[0]
mov o0.x, r4.x
dp4 r4.x, r3, cb0[1]
mov o0.y, r4.x
dp4 r4.x, r3, cb0[2]
dp4 r3.x, r3, cb0[3]
mov o0.z, r4.x
mov o0.w, r3.x
mov o1.xy, v[2][2].xy
mov o1.z, l(0.5)
emit_stream m0
cut_stream m0
mov r0.w, l(1)
dp4 r3.x, r0, cb0[0]
mov o0.x, r3.x
dp4 r3.x, r0, cb0[1]
mov o0.y, r3.x
dp4 r3.x, r0, cb0[2]
dp4 r0.x, r0, cb0[3]
mov o0.z, r3.x
mov o0.w, r0.x
mov o1.xy, v[0][2].xy
mov o1.z, l(0.75)
emit_stream m0
mov r1.w, l(1)
dp4 r0.x, r1, cb0[0]
mov o0.x, r0.x
dp4 r0.x, r1, cb0[1]
mov o0.y, r0.x
dp4 r0.x, r1, cb0[2]
dp4 r0.y, r1, cb0[3]
mov o0.z, r0.x
mov o0.w, r0.y
mov o1.xy, v[1][2].xy
mov o1.z, l(0.75)
emit_stream m0
mov r2.w, l(1)
dp4 r0.x, r2, cb0[0]
mov o0.x, r0.x
dp4 r0.x, r2, cb0[1]
mov o0.y, r0.x
dp4 r0.x, r2, cb0[2]
dp4 r0.y, r2, cb0[3]
mov o0.z, r0.x
mov o0.w, r0.y
mov o1.xy, v[2][2].xy
mov o1.z, l(0.75)
emit_stream m0
cut_stream m0
ret
