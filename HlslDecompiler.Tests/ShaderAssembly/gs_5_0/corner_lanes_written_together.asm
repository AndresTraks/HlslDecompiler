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
sincos r0.x, r1.x, v[0][0].w
mov r1.y, r1.x
mov r1.z, r0.x
sincos r1.x, null, -v[0][0].w
add r0.xy, -r1.zy, -r1.yx
mov r2.xyz, v[0][0].xyz
mov r2.w, l(1)
dp4 r3.x, r2, cb0[0]
dp4 r3.y, r2, cb0[1]
mad r0.xy, r0.xy, cb0[8].xx, r3.xy
dp4 r0.z, r2, cb0[2]
dp4 r0.w, r2, cb0[3]
dp4 r1.w, r0, cb0[4]
mov o0.x, r1.w
dp4 r1.w, r0, cb0[5]
mov o0.y, r1.w
dp4 r1.w, r0, cb0[6]
dp4 r2.x, r0, cb0[7]
mov o0.z, r1.w
mov o0.w, r2.x
mov o1.xy, l(0, 0, 0, 0)
mov o2.x, v[0][1].x
emit_stream m0
add r2, -r1.yxzy, r1.zyyx
add r1.xy, r1.zy, r1.yx
mad r1.xy, r1.xy, cb0[8].xx, r3.xy
mad r0.xy, r2.xy, cb0[8].xx, r3.xy
mad r2.xy, r2.zw, cb0[8].xx, r3.xy
dp4 r3.x, r0, cb0[4]
mov o0.x, r3.x
dp4 r3.x, r0, cb0[5]
mov o0.y, r3.x
dp4 r3.x, r0, cb0[6]
dp4 r0.x, r0, cb0[7]
mov r2.zw, r0.zw
mov o0.z, r3.x
mov o0.w, r0.x
mov o1.xy, l(0, 1, 0, 0)
mov o2.x, v[0][1].x
emit_stream m0
dp4 r0.x, r2, cb0[4]
mov o0.x, r0.x
dp4 r0.x, r2, cb0[5]
mov o0.y, r0.x
dp4 r0.x, r2, cb0[6]
dp4 r0.y, r2, cb0[7]
mov r1.zw, r2.zw
mov o0.z, r0.x
mov o0.w, r0.y
mov o1.xy, l(1, 0, 0, 0)
mov o2.x, v[0][1].x
emit_stream m0
dp4 r0.x, r1, cb0[4]
mov o0.x, r0.x
dp4 r0.x, r1, cb0[5]
mov o0.y, r0.x
dp4 r0.x, r1, cb0[6]
dp4 r0.y, r1, cb0[7]
mov o0.z, r0.x
mov o0.w, r0.y
mov o1.xy, l(1, 1, 0, 0)
mov o2.x, v[0][1].x
emit_stream m0
ret
