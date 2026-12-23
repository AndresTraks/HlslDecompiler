gs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[5], immediateIndexed
dcl_input v[3][0].xyz
dcl_input v[3][1].xyz
dcl_temps 2
dcl_inputprimitive triangle
dcl_stream m0
dcl_outputtopology pointlist
dcl_output_siv o0, position
dcl_output o1.xyz
dcl_output_siv o2.x, clip_distance
dcl_stream m1
dcl_outputtopology pointlist
dcl_output o0.xyz
dcl_maxout 3
mov r0.xyz, v[0][0].xyz
mov r0.w, l(1)
dp4 r1.x, r0, cb0[0]
mov o0.x, r1.x
dp4 r1.x, r0, cb0[1]
mov o0.y, r1.x
dp4 r1.x, r0, cb0[2]
mov o0.z, r1.x
dp4 r1.x, r0, cb0[3]
dp4 r0.x, r0, cb0[4]
mov o0.w, r1.x
mov o1.xyz, v[0][1].xyz
mov o2.x, r0.x
emit_stream m0
mov r0.xyz, v[1][0].xyz
mov r0.w, l(1)
dp4 r1.x, r0, cb0[0]
mov o0.x, r1.x
dp4 r1.x, r0, cb0[1]
mov o0.y, r1.x
dp4 r1.x, r0, cb0[2]
mov o0.z, r1.x
dp4 r1.x, r0, cb0[3]
dp4 r0.x, r0, cb0[4]
mov o0.w, r1.x
mov o1.xyz, v[1][1].xyz
mov o2.x, r0.x
emit_stream m0
mov r0.xyz, v[2][0].xyz
mov r0.w, l(1)
dp4 r1.x, r0, cb0[0]
mov o0.x, r1.x
dp4 r1.x, r0, cb0[1]
mov o0.y, r1.x
dp4 r1.x, r0, cb0[2]
mov o0.z, r1.x
dp4 r1.x, r0, cb0[3]
dp4 r0.x, r0, cb0[4]
mov o0.w, r1.x
mov o1.xyz, v[2][1].xyz
mov o2.x, r0.x
emit_stream m0
add r0.xyz, v[1][0].xyz, v[0][0].xyz
add r0.xyz, r0.xyz, v[2][0].xyz
mul r0.xyz, r0.xyz, l(0.333333343, 0.333333343, 0.333333343, 0)
mov o0.xyz, r0.xyz
emit_stream m1
ret
