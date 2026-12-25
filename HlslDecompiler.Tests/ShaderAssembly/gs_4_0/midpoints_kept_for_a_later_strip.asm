gs_4_0
dcl_constantbuffer CB0[4], immediateIndexed
dcl_input v[3][0].xyz
dcl_input v[3][1].xy
dcl_temps 5
dcl_inputprimitive triangle
dcl_outputtopology trianglestrip
dcl_output_siv o0, position
dcl_output o1.xy
dcl_maxout 8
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
mov o1.xy, v[0][1].xy
emit
add r0.xyz, v[1][0].xyz, v[0][0].xyz
mul r0.xyz, r0.xyz, l(0.5, 0.5, 0.5, 0)
mov r0.w, l(1)
dp4 r1.x, r0, cb0[0]
mov o0.x, r1.x
dp4 r1.y, r0, cb0[1]
mov o0.y, r1.y
dp4 r1.z, r0, cb0[2]
dp4 r0.x, r0, cb0[3]
mov o0.z, r1.z
mov o0.w, r0.x
add r0.yz, v[1][1].xy, v[0][1].xy
mul r0.yz, r0.yz, l(0, 0.5, 0.5, 0)
mov o1.xy, r0.yz
emit
add r2.xyz, v[0][0].xyz, v[2][0].xyz
mul r2.xyz, r2.xyz, l(0.5, 0.5, 0.5, 0)
mov r2.w, l(1)
dp4 r0.w, r2, cb0[0]
mov o0.x, r0.w
dp4 r0.w, r2, cb0[1]
mov o0.y, r0.w
dp4 r0.w, r2, cb0[2]
dp4 r1.w, r2, cb0[3]
mov o0.z, r0.w
mov o0.w, r1.w
add r2.xy, v[0][1].xy, v[2][1].xy
mul r2.xy, r2.xy, l(0.5, 0.5, 0, 0)
mov o1.xy, r2.xy
emit
add r2.xyz, v[2][0].xyz, v[1][0].xyz
mul r2.xyz, r2.xyz, l(0.5, 0.5, 0.5, 0)
mov r2.w, l(1)
dp4 r0.w, r2, cb0[0]
mov o0.x, r0.w
dp4 r1.w, r2, cb0[1]
mov o0.y, r1.w
dp4 r3.x, r2, cb0[2]
dp4 r2.x, r2, cb0[3]
mov o0.z, r3.x
mov o0.w, r2.x
add r2.yz, v[2][1].xy, v[1][1].xy
mul r2.yz, r2.yz, l(0, 0.5, 0.5, 0)
mov o1.xy, r2.yz
emit
mov r4.xyz, v[2][0].xyz
mov r4.w, l(1)
dp4 r2.w, r4, cb0[0]
mov o0.x, r2.w
dp4 r2.w, r4, cb0[1]
mov o0.y, r2.w
dp4 r2.w, r4, cb0[2]
dp4 r3.y, r4, cb0[3]
mov o0.z, r2.w
mov o0.w, r3.y
mov o1.xy, v[2][1].xy
emit
cut
mov o0.x, r1.x
mov o0.y, r1.y
mov o0.z, r1.z
mov o0.w, r0.x
mov o1.xy, r0.yz
emit
mov r4.xyz, v[1][0].xyz
mov r4.w, l(1)
dp4 r0.x, r4, cb0[0]
mov o0.x, r0.x
dp4 r0.x, r4, cb0[1]
mov o0.y, r0.x
dp4 r0.x, r4, cb0[2]
dp4 r0.y, r4, cb0[3]
mov o0.z, r0.x
mov o0.w, r0.y
mov o1.xy, v[1][1].xy
emit
mov o0.x, r0.w
mov o0.y, r1.w
mov o0.z, r3.x
mov o0.w, r2.x
mov o1.xy, r2.yz
emit
ret
