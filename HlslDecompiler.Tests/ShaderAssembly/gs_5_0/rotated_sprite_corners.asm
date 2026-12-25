gs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[9], immediateIndexed
dcl_input v[1][0].xyz
dcl_input v[1][0].w
dcl_input v[1][1].x
dcl_temps 4
dcl_inputprimitive point
dcl_stream m0
dcl_outputtopology trianglestrip
dcl_output_siv o0, position
dcl_output o1.xy
dcl_output_siv o2.x, rendertarget_array_index
dcl_maxout 4
mov r0.zw, l(0, 0, 0, 0)
sincos r1.x, r2.x, v[0][0].w
mov r3.z, r1.x
mov r3.y, r2.x
mov r3.x, -r1.x
dp2 r1.x, l(-1, -1, 0, 0), r3.yz
dp2 r1.y, l(-1, -1, 0, 0), r3.xy
mul r0.xy, r1.xy, cb0[8].xx
mov r1.xyz, v[0][0].xyz
mov r1.w, l(1)
dp4 r2.x, r1, cb0[0]
dp4 r2.y, r1, cb0[1]
dp4 r2.z, r1, cb0[2]
dp4 r2.w, r1, cb0[3]
add r0, r0, r2
dp4 r1.x, r0, cb0[4]
mov o0.x, r1.x
dp4 r1.x, r0, cb0[5]
mov o0.y, r1.x
dp4 r1.x, r0, cb0[6]
dp4 r0.x, r0, cb0[7]
mov o0.z, r1.x
mov o0.w, r0.x
mov o1.xy, l(0, 0, 0, 0)
mov o2.x, v[0][1].x
emit_stream m0
mov r0.zw, l(0, 0, 0, 0)
dp2 r1.x, l(-1, 1, 0, 0), r3.yz
dp2 r1.y, l(-1, 1, 0, 0), r3.xy
mul r0.xy, r1.xy, cb0[8].xx
add r0, r0, r2
dp4 r1.x, r0, cb0[4]
mov o0.x, r1.x
dp4 r1.x, r0, cb0[5]
mov o0.y, r1.x
dp4 r1.x, r0, cb0[6]
dp4 r0.x, r0, cb0[7]
mov o0.z, r1.x
mov o0.w, r0.x
mov o1.xy, l(0, 1, 0, 0)
mov o2.x, v[0][1].x
emit_stream m0
dp2 r0.x, l(1, -1, 0, 0), r3.yz
dp2 r1.x, l(1, 1, 0, 0), r3.yz
dp2 r0.y, l(1, -1, 0, 0), r3.xy
dp2 r1.y, l(1, 1, 0, 0), r3.xy
mul r1.xy, r1.xy, cb0[8].xx
mul r0.xy, r0.xy, cb0[8].xx
mov r0.zw, l(0, 0, 0, 0)
add r0, r0, r2
dp4 r3.x, r0, cb0[4]
mov o0.x, r3.x
dp4 r3.x, r0, cb0[5]
mov o0.y, r3.x
dp4 r3.x, r0, cb0[6]
dp4 r0.x, r0, cb0[7]
mov o0.z, r3.x
mov o0.w, r0.x
mov o1.xy, l(1, 0, 0, 0)
mov o2.x, v[0][1].x
emit_stream m0
mov r1.zw, l(0, 0, 0, 0)
add r0, r1, r2
dp4 r1.x, r0, cb0[4]
mov o0.x, r1.x
dp4 r1.x, r0, cb0[5]
mov o0.y, r1.x
dp4 r1.x, r0, cb0[6]
dp4 r0.x, r0, cb0[7]
mov o0.z, r1.x
mov o0.w, r0.x
mov o1.xy, l(1, 1, 0, 0)
mov o2.x, v[0][1].x
emit_stream m0
ret
