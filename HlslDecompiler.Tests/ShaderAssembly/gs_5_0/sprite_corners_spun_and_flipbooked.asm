gs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[5], immediateIndexed
dcl_input v[1][0].xyz
dcl_input v[1][0].w
dcl_input v[1][1].x
dcl_temps 5
dcl_inputprimitive point
dcl_stream m0
dcl_outputtopology trianglestrip
dcl_output_siv o0, position
dcl_output o1.xy
dcl_output o1.z
dcl_maxout 4
div_sat r0.x, v[0][0].w, cb0[4].z
ge r0.y, r0.x, l(1)
if_nz r0.y
ret
endif
mad r0.y, r0.x, l(0.899999976), l(0.100000001)
mul r0.z, v[0][0].w, v[0][1].x
sincos r1.x, r2.x, r0.z
mul r0.z, r0.x, cb0[4].x
mul r0.z, r0.z, cb0[4].y
round_ni r0.z, r0.z
div r0.z, r0.z, cb0[4].x
ge r0.w, r0.z, -r0.z
frc r1.y, |r0.z|
movc r0.w, r0.w, r1.y, -r1.y
mul r3.x, r0.w, cb0[4].x
round_ni r3.y, r0.z
div r0.zw, r3.xy, cb0[4].xy
add r3.y, -r1.x, -r2.x
add r3.z, -r1.x, r2.x
mul r4.xy, r0.yy, r3.yz
mov r4.zw, l(0, 0, 0, 1)
add r4.xyz, r4.xyz, v[0][0].xyz
dp4 r1.y, r4, cb0[0]
dp4 r1.z, r4, cb0[1]
dp4 r1.w, r4, cb0[2]
dp4 r2.y, r4, cb0[3]
add r0.x, -r0.x, l(1)
mov o0.x, r1.y
mov o0.y, r1.z
mov o0.z, r1.w
mov o0.w, r2.y
mov o1.xy, r0.zw
mov o1.z, r0.x
emit_stream m0
add r3.w, r1.x, r2.x
mul r4.xy, r0.yy, r3.zw
mov r4.zw, l(0, 0, 0, 1)
add r4.xyz, r4.xyz, v[0][0].xyz
dp4 r1.y, r4, cb0[0]
dp4 r1.z, r4, cb0[1]
dp4 r1.w, r4, cb0[2]
dp4 r2.y, r4, cb0[3]
div r4, l(1, 0, 0, 1), cb0[4].xyxy
add r4, r0.zwzw, r4
mov o0.x, r1.y
mov o0.y, r1.z
mov o0.z, r1.w
mov o0.w, r2.y
mov o1.xy, r4.xy
mov o1.z, r0.x
emit_stream m0
add r3.x, r1.x, -r2.x
mul r1.xy, r0.yy, r3.xy
mov r1.zw, l(0, 0, 0, 1)
add r1.xyz, r1.xyz, v[0][0].xyz
dp4 r2.x, r1, cb0[0]
dp4 r2.y, r1, cb0[1]
dp4 r2.z, r1, cb0[2]
dp4 r1.x, r1, cb0[3]
mov o0.x, r2.x
mov o0.y, r2.y
mov o0.z, r2.z
mov o0.w, r1.x
mov o1.xy, r4.zw
mov o1.z, r0.x
emit_stream m0
mul r1.xy, r0.yy, r3.wx
mov r1.zw, l(0, 0, 0, 1)
add r1.xyz, r1.xyz, v[0][0].xyz
dp4 r0.y, r1, cb0[0]
dp4 r2.x, r1, cb0[1]
dp4 r2.y, r1, cb0[2]
dp4 r1.x, r1, cb0[3]
div r1.yz, l(1, 1, 1, 1), cb0[4].xy
add r0.zw, r0.zw, r1.yz
mov o0.x, r0.y
mov o0.y, r2.x
mov o0.z, r2.y
mov o0.w, r1.x
mov o1.xy, r0.zw
mov o1.z, r0.x
emit_stream m0
ret
