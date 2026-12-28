cbuffer Bones : register(b0)
{
	float4 dq[96];
	float4x4 viewProj;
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
	r0.xy = i.blendindices.xy << 1;
	r0.zw = r0.xy + int2(1, 1);
	r1 = i.blendweight.y * dq[r0.w];
	r1 = dq[r0.z] * i.blendweight.x + r1;
	r2 = i.blendweight.y * dq[r0.y];
	r0 = asint(dq[r0.x] * i.blendweight.x + r2);
	r2.x = dot(asfloat(r0), asfloat(r0));
	r2.x = sqrt(r2.x);
	r1 = r1 / r2.x;
	r0 = asint(asfloat(r0) / r2.x);
	r2.xyz = asfloat(r0.xyz) * r1.www;
	r2.xyz = asfloat(r0.www) * r1.xyz + -(r2.xyz);
	r3 = r1.yzx * asfloat(r0.zxy);
	r1.xyz = asfloat(r0.yzx) * r1.zxy + -(r3.xyz);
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
