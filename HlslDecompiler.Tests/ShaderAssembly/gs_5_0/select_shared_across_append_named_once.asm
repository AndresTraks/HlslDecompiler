gs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[5], immediateIndexed
dcl_input v[1][0].xyz
dcl_input v[1][1]
dcl_input vPrim
dcl_temps 3
dcl_inputprimitive point
dcl_stream m0
dcl_outputtopology linestrip
dcl_output_siv o0, position
dcl_output o1
dcl_maxout 2
mov r0.xzw, l(0, 0, 0, 1)
mov r0.y, cb0[4].x
movc r0.xyz, vPrim, r0.xyz, r0.yzz
add r1.xyz, -r0.xyz, v[0][0].xyz
add r0.xyz, r0.xyz, v[0][0].xyz
mov r1.w, l(1)
dp4 r2.x, r1, cb0[0]
mov o0.x, r2.x
dp4 r2.x, r1, cb0[1]
mov o0.y, r2.x
dp4 r2.x, r1, cb0[2]
dp4 r1.x, r1, cb0[3]
mov o0.z, r2.x
mov o0.w, r1.x
mov o1, v[0][1]
emit_stream m0
dp4 r1.x, r0, cb0[0]
mov o0.x, r1.x
dp4 r1.x, r0, cb0[1]
mov o0.y, r1.x
dp4 r1.x, r0, cb0[2]
dp4 r0.x, r0, cb0[3]
mov o0.z, r1.x
mov o0.w, r0.x
mov o1, v[0][1]
emit_stream m0
ret
