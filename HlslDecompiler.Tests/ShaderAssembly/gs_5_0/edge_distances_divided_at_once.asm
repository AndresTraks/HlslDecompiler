gs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_input_siv v[3][0], position
dcl_input v[3][1].xyz
dcl_temps 3
dcl_inputprimitive triangle
dcl_stream m0
dcl_outputtopology trianglestrip
dcl_output_siv o0, position
dcl_output o1.xyz
dcl_output o2.xyz
dcl_maxout 3
mov o0, v[0][0]
mov o1.xyz, v[0][1].xyz
mul r0.xy, cb0[0].xy, v[1][0].xy
div r0.xy, r0.xy, v[1][0].ww
mul r0.zw, cb0[0].xy, v[2][0].xy
div r0.zw, r0.zw, v[2][0].ww
add r1.xy, -r0.xy, r0.zw
dp2 r1.x, r1.xy, r1.xy
sqrt r1.x, r1.x
mul r2.xy, cb0[0].xy, v[0][0].xy
div r2.xy, r2.xy, v[0][0].ww
add r0, r0, -r2.xyxy
mul r1.w, r0.x, r0.w
mad r1.w, r0.z, r0.y, -r1.w
dp2 r0.z, r0.zw, r0.zw
dp2 r0.x, r0.xy, r0.xy
sqrt r1.yz, r0.zx
div r0.xyz, |r1.www|, r1.xyz
mov o2.x, r0.x
mov o2.yz, l(0, 0, 0, 0)
emit_stream m0
mov o0, v[1][0]
mov o1.xyz, v[1][1].xyz
mov o2.xz, l(0, 0, 0, 0)
mov o2.y, r0.y
emit_stream m0
mov o0, v[2][0]
mov o1.xyz, v[2][1].xyz
mov o2.xy, l(0, 0, 0, 0)
mov o2.z, r0.z
emit_stream m0
ret
