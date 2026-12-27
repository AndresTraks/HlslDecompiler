cbuffer C : register(b0)
{
	float4 factors;
	float3 eye;
};

struct HS_IN
{
	float3 position : POSITION;
	float3 normal : NORMAL;
};

struct HS_OUT
{
	float3 position : POSITION;
	float3 normal : NORMAL;
};

struct HS_CONST
{
	float edges[4] : SV_TessFactor;
	float inside[2] : SV_InsideTessFactor;
	float3 center : CENTER;
};

HS_CONST constants(InputPatch<HS_IN, 4> patch, uint sv_primitiveid : SV_PrimitiveID)
{
	HS_CONST o;

	int4 r0;
	float4 r1;
	r0.xyz = asint(patch[1].position.xyz + patch[0].position.xyz);
	r0.xyz = asint(asfloat(r0.xyz) + patch[2].position.xyz);
	r0.xyz = asint(asfloat(r0.xyz) + patch[3].position.xyz);
	r1.xyz = asfloat(r0.xyz) * float3(0.25, 0.25, 0.25) + -(eye.xyz);
	r0.w = asint(dot(r1.xyz, r1.xyz));
	r0.w = asint(sqrt(asfloat(r0.w)));
	r1.z = factors.x / asfloat(r0.w);
	r1.xy = r1.zz * float2(3, 4);
	r1.xyw = min(r1.xyz, float3(32, 32, 32));
	r0.w = asint(r1.z + r1.z);
	o.edges[1] = min(asfloat(r0.w), 32);
	o.edges[0] = r1.w;
	o.edges[2] = r1.x;
	o.edges[3] = r1.y;
	o.inside[0] = r1.w;
	o.inside[1] = r1.w;
	r0.w = sv_primitiveid & 1;
	r0.w = asint((float)(uint)r0.w);
	o.center = asfloat(r0.xyz) * float3(0.25, 0.25, 0.25) + asfloat(r0.www);

	return o;
}

[domain("quad")]
[partitioning("fractional_odd")]
[outputtopology("triangle_cw")]
[outputcontrolpoints(4)]
[patchconstantfunc("constants")]
[maxtessfactor(32.0)]
HS_OUT main(InputPatch<HS_IN, 4> patch, uint sv_outputcontrolpointid : SV_OutputControlPointID)
{
	HS_OUT o;

	float2 r0;
	r0.x = sv_outputcontrolpointid;
	o.position = patch[r0.x].position.xyz;
	r0.y = dot(patch[r0.x].normal.xyz, patch[r0.x].normal.xyz);
	r0.y = rsqrt(r0.y);
	o.normal = r0.yyy * patch[r0.x].normal.xyz;

	return o;
}
