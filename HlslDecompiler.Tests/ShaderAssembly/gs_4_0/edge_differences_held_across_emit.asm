gs_4_0
dcl_constantbuffer CB0[1], immediateIndexed
dcl_input_siv v[3][0], position
dcl_input v[3][1].xy
dcl_temps 3
dcl_inputprimitive triangle
dcl_outputtopology trianglestrip
dcl_output_siv o0, position
dcl_output o1.xy
dcl_output o2.xyz
dcl_maxout 3
mov o0, v[0][0]
mov o1.xy, v[0][1].xy
mul r0.xy, cb0[0].xy, v[1][0].xy
div r0.xy, r0.xy, v[1][0].ww
mul r1.xy, cb0[0].xy, v[2][0].xy
div r0.zw, r1.xy, v[2][0].ww
add r1.xy, -r0.xy, r0.zw
dp2 r1.x, r1.xy, r1.xy
sqrt r1.x, r1.x
mul r2, cb0[0].xyxy, v[0][0].xyxy
div r2, r2, v[0][0].w
add r0, r0, -r2
mul r1.y, r0.w, r0.x
mad r1.y, r0.y, r0.z, -r1.y
div r1.x, |r1.y|, r1.x
mov o2.x, r1.x
mov o2.yz, l(0, 0, 0, 0)
emit
mov o0, v[1][0]
mov o1.xy, v[1][1].xy
mov o2.xz, l(0, 0, 0, 0)
dp2 r0.x, r0.xy, r0.xy
dp2 r0.y, r0.zw, r0.zw
sqrt r2.xy, r0.xy
div r0.xy, |r1.yy|, r2.xy
mov o2.y, r0.y
emit
mov o0, v[2][0]
mov o1.xy, v[2][1].xy
mov o2.xy, l(0, 0, 0, 0)
mov o2.z, r0.x
emit
ret
