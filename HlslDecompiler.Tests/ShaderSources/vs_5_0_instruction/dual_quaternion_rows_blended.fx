cbuffer cb : register(b0)
{
	float4x4 viewProj;
	float2x4 dq[64];
};

struct VS_IN
{
	float3 position : POSITION;
	uint4 blendindices : BLENDINDICES;
	float4 blendweight : BLENDWEIGHT;
};

float4 main(VS_IN i) : SV_Position
{
	float4 o;

	int4 r0;
	float4 r1;
	float4 r2;
	int3 r3;
	float4 r4;
	float4 r5;
	float4 r6;
	r0 = i.blendindices << int4(2, 2, 2, 2);
	r1.x = transpose(dq[r0.y / 4])[0].x;
	r1.y = transpose(dq[r0.y / 4])[1].x;
	r1.z = transpose(dq[r0.y / 4])[2].x;
	r1.w = transpose(dq[r0.y / 4])[3].x;
	r2.x = transpose(dq[r0.x / 4])[0].x;
	r2.y = transpose(dq[r0.x / 4])[1].x;
	r2.z = transpose(dq[r0.x / 4])[2].x;
	r2.w = transpose(dq[r0.x / 4])[3].x;
	r3.x = asint(dot(r1, r2));
	r3.x = (asfloat(r3.x) < 0) ? -1 : 0;
	r3.x = asint((r3.x != 0) ? -(i.blendweight.y) : i.blendweight.y);
	r4.x = asfloat(r3.x) * transpose(dq[r0.y / 4])[0].y;
	r4.y = asfloat(r3.x) * transpose(dq[r0.y / 4])[1].y;
	r4.z = asfloat(r3.x) * transpose(dq[r0.y / 4])[2].y;
	r4.w = asfloat(r3.x) * transpose(dq[r0.y / 4])[3].y;
	r5.x = i.blendweight.x * transpose(dq[r0.x / 4])[0].y;
	r5.y = i.blendweight.x * transpose(dq[r0.x / 4])[1].y;
	r5.z = i.blendweight.x * transpose(dq[r0.x / 4])[2].y;
	r5.w = i.blendweight.x * transpose(dq[r0.x / 4])[3].y;
	r4 = r4 + r5;
	r5.x = transpose(dq[r0.z / 4])[0].x;
	r5.y = transpose(dq[r0.z / 4])[1].x;
	r5.z = transpose(dq[r0.z / 4])[2].x;
	r5.w = transpose(dq[r0.z / 4])[3].x;
	r0.y = asint(dot(r5, r2));
	r0.y = (asfloat(r0.y) < 0) ? -1 : 0;
	r0.y = asint((r0.y != 0) ? -(i.blendweight.z) : i.blendweight.z);
	r6.x = asfloat(r0.y) * transpose(dq[r0.z / 4])[0].y;
	r6.y = asfloat(r0.y) * transpose(dq[r0.z / 4])[1].y;
	r6.z = asfloat(r0.y) * transpose(dq[r0.z / 4])[2].y;
	r6.w = asfloat(r0.y) * transpose(dq[r0.z / 4])[3].y;
	r4 = r4 + r6;
	r6.x = transpose(dq[r0.w / 4])[0].x;
	r6.y = transpose(dq[r0.w / 4])[1].x;
	r6.z = transpose(dq[r0.w / 4])[2].x;
	r6.w = transpose(dq[r0.w / 4])[3].x;
	r0.z = asint(dot(r6, r2));
	r0.z = (asfloat(r0.z) < 0) ? -1 : 0;
	r0.z = asint((r0.z != 0) ? -(i.blendweight.w) : i.blendweight.w);
	r2.x = asfloat(r0.z) * transpose(dq[r0.w / 4])[0].y;
	r2.y = asfloat(r0.z) * transpose(dq[r0.w / 4])[1].y;
	r2.z = asfloat(r0.z) * transpose(dq[r0.w / 4])[2].y;
	r2.w = asfloat(r0.z) * transpose(dq[r0.w / 4])[3].y;
	r2 = r2 + r4;
	r4.x = i.blendweight.x * transpose(dq[r0.x / 4])[0].x;
	r4.y = i.blendweight.x * transpose(dq[r0.x / 4])[1].x;
	r4.z = i.blendweight.x * transpose(dq[r0.x / 4])[2].x;
	r4.w = i.blendweight.x * transpose(dq[r0.x / 4])[3].x;
	r1 = r1 * asfloat(r3.x) + r4;
	r1 = r5 * asfloat(r0.y) + r1;
	r0 = asint(r6 * asfloat(r0.z) + r1);
	r1.x = dot(asfloat(r0), asfloat(r0));
	r1.x = sqrt(r1.x);
	r2 = r2 / r1.x;
	r0 = asint(asfloat(r0) / r1.x);
	r1.xyz = asfloat(r0.xyz) * r2.www;
	r1.xyz = asfloat(r0.www) * r2.xyz + -(r1.xyz);
	r3 = asint(r2.yzx * asfloat(r0.zxy));
	r2.xyz = asfloat(r0.yzx) * r2.zxy + -(asfloat(r3.xyz));
	r1.xyz = r1.xyz + r2.xyz;
	r2.xyz = asfloat(r0.xyz) * i.position.zxy;
	r2.xyz = asfloat(r0.zxy) * i.position.xyz + -(r2.xyz);
	r2.xyz = asfloat(r0.www) * i.position.yzx + r2.xyz;
	r3 = asint(asfloat(r0.zxy) * r2.xyz);
	r0.xyz = asint(asfloat(r0.yzx) * r2.yzx + -(asfloat(r3.xyz)));
	r0.xyz = asint(asfloat(r0.xyz) * float3(2, 2, 2) + i.position.xyz);
	r0.xyz = asint(r1.xyz * float3(2, 2, 2) + asfloat(r0.xyz));
	r0.w = 1065353216;
	o.x = dot(asfloat(r0), transpose(viewProj)[0]);
	o.y = dot(asfloat(r0), transpose(viewProj)[1]);
	o.z = dot(asfloat(r0), transpose(viewProj)[2]);
	o.w = dot(asfloat(r0), transpose(viewProj)[3]);

	return o;
}
