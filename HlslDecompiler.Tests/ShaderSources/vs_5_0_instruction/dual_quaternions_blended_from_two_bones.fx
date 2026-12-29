cbuffer cb : register(b0)
{
	float4x4 viewProj;
	float4 dq[128];
};

struct VS_IN
{
	float3 position : POSITION;
	uint2 blendindices : BLENDINDICES;
	float2 blendweight : BLENDWEIGHT;
};

float4 main(VS_IN i) : SV_Position
{
	float4 o;

	int4 r0;
	float4 r1;
	float4 r2;
	float3 r3;
	r0.xy = i.blendindices.xy << int2(1, 1);
	r0.z = asint(dot(dq[r0.x], dq[r0.y]));
	r0.z = (asfloat(r0.z) < 0) ? -1 : 0;
	r1 = (r0.z != 0) ? -(dq[r0.y]) : dq[r0.y];
	r1 = r1 * i.blendweight.y;
	r1 = dq[r0.x] * i.blendweight.x + r1;
	r0.x = asint(dot(r1, r1));
	r0.x = asint(sqrt(asfloat(r0.x)));
	r0.yw = (int2(1, 1) & ~(int2(2147483647, 2147483647) << int2(1, 1))) | ((i.blendindices.xy << int2(1, 1)) & (int2(2147483647, 2147483647) << int2(1, 1)));
	r2 = (r0.z != 0) ? -(dq[r0.w]) : dq[r0.w];
	r2 = r2 * i.blendweight.y;
	r2 = dq[r0.y] * i.blendweight.x + r2;
	r2 = r2 / asfloat(r0.x);
	r0 = asint(r1 / asfloat(r0.x));
	r1.xyz = asfloat(r0.xyz) * r2.www;
	r1.xyz = asfloat(r0.www) * r2.xyz + -(r1.xyz);
	r3 = r2.yzx * asfloat(r0.zxy);
	r2.xyz = asfloat(r0.yzx) * r2.zxy + -(r3.xyz);
	r1.xyz = r1.xyz + r2.xyz;
	r2.xyz = asfloat(r0.xyz) * i.position.zxy;
	r2.xyz = asfloat(r0.zxy) * i.position.xyz + -(r2.xyz);
	r2.xyz = asfloat(r0.www) * i.position.yzx + r2.xyz;
	r3 = asfloat(r0.zxy) * r2.xyz;
	r0.xyz = asint(asfloat(r0.yzx) * r2.yzx + -(r3.xyz));
	r0.xyz = asint(asfloat(r0.xyz) * float3(2, 2, 2) + i.position.xyz);
	r0.xyz = asint(r1.xyz * float3(2, 2, 2) + asfloat(r0.xyz));
	r0.w = 1065353216;
	o.x = dot(asfloat(r0), transpose(viewProj)[0]);
	o.y = dot(asfloat(r0), transpose(viewProj)[1]);
	o.z = dot(asfloat(r0), transpose(viewProj)[2]);
	o.w = dot(asfloat(r0), transpose(viewProj)[3]);

	return o;
}
