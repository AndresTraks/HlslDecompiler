vs_5_1
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[4], dynamicIndexed
dcl_constantbuffer CB1[4], dynamicIndexed
dcl_constantbuffer CB2[4], dynamicIndexed
dcl_constantbuffer CB3[4], dynamicIndexed
dcl_constantbuffer CB4[4], dynamicIndexed
dcl_constantbuffer CB5[4], dynamicIndexed
dcl_constantbuffer CB6[4], dynamicIndexed
dcl_constantbuffer CB7[4], dynamicIndexed
dcl_constantbuffer CB8[4], dynamicIndexed
dcl_constantbuffer CB9[4], dynamicIndexed
dcl_constantbuffer CB10[4], dynamicIndexed
dcl_constantbuffer CB11[4], dynamicIndexed
dcl_constantbuffer CB12[4], dynamicIndexed
dcl_constantbuffer CB13[4], dynamicIndexed
dcl_constantbuffer CB14[4], dynamicIndexed
dcl_constantbuffer CB15[4], dynamicIndexed
dcl_input v0
dcl_input v1.xy
dcl_input v2.x
dcl_output_siv o0, position
dcl_temps 3
mov r0.x, v1.x
dp4 r1.x, v0, cb[r0.x + 0][0]
dp4 r1.y, v0, cb[r0.x + 0][1]
dp4 r1.z, v0, cb[r0.x + 0][2]
dp4 r1.w, v0, cb[r0.x + 0][3]
mov r0.x, v1.y
dp4 r2.x, v0, cb[r0.x + 0][0]
dp4 r2.y, v0, cb[r0.x + 0][1]
dp4 r2.z, v0, cb[r0.x + 0][2]
dp4 r2.w, v0, cb[r0.x + 0][3]
add r0.x, -v2.x, l(1)
mul r0, r0.x, r2
mad r0, r1, v2.x, r0
dp4 r1.x, v0, cb3[0]
dp4 r1.y, v0, cb3[1]
dp4 r1.z, v0, cb3[2]
dp4 r1.w, v0, cb3[3]
add o0, r0, r1
ret
