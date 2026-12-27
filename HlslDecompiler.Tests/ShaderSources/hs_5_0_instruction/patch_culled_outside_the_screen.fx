cbuffer Tess : register(b0)
{
	float4x4 viewProj;
	float factor;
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
	float edges[3] : SV_TessFactor;
	float inside : SV_InsideTessFactor;
	float3 position3 : POSITION3;
};

HS_CONST constants(InputPatch<HS_IN, 3> patch)
{
	HS_CONST o;

	int4 r0;
	int4 r1;
	r0.x = asint(patch[0].normal.x * 0.100000001 + patch[0].position.x);
	r0.y = asint(patch[1].normal.x * 0.100000001 + patch[1].position.x);
	r0.x = asint(asfloat(r0.y) + asfloat(r0.x));
	r0.y = asint(patch[2].normal.x * 0.100000001 + patch[2].position.x);
	r0.x = asint(asfloat(r0.y) + asfloat(r0.x));
	o.position3.x = asfloat(r0.x) * 0.333333343;
	r0.x = asint(patch[0].normal.y * 0.100000001 + patch[0].position.y);
	r0.y = asint(patch[1].normal.y * 0.100000001 + patch[1].position.y);
	r0.x = asint(asfloat(r0.y) + asfloat(r0.x));
	r0.y = asint(patch[2].normal.y * 0.100000001 + patch[2].position.y);
	r0.x = asint(asfloat(r0.y) + asfloat(r0.x));
	o.position3.y = asfloat(r0.x) * 0.333333343;
	r0.x = asint(patch[0].normal.z * 0.100000001 + patch[0].position.z);
	r0.y = asint(patch[1].normal.z * 0.100000001 + patch[1].position.z);
	r0.x = asint(asfloat(r0.y) + asfloat(r0.x));
	r0.y = asint(patch[2].normal.z * 0.100000001 + patch[2].position.z);
	r0.x = asint(asfloat(r0.y) + asfloat(r0.x));
	o.position3.z = asfloat(r0.x) * 0.333333343;
	r0.xyz = asint(patch[0].position.xyz);
	r0.w = 1065353216;
	r1.x = asint(dot(asfloat(r0), transpose(viewProj)[0]));
	r1.y = asint(dot(asfloat(r0), transpose(viewProj)[3]));
	r0.x = asint(dot(asfloat(r0), transpose(viewProj)[1]));
	r0.y = (asfloat(r1.x) < -(asfloat(r1.y))) ? -1 : 0;
	r0.z = (asfloat(r1.y) < asfloat(r1.x)) ? -1 : 0;
	r0.y = r0.z | r0.y;
	r0.z = (asfloat(r0.x) < -(asfloat(r1.y))) ? -1 : 0;
	r0.x = (asfloat(r1.y) < asfloat(r0.x)) ? -1 : 0;
	r0.y = r0.z | r0.y;
	r0.x = r0.x | r0.y;
	r1.xyz = asint(patch[1].position.xyz);
	r1.w = 1065353216;
	r0.y = asint(dot(asfloat(r1), transpose(viewProj)[0]));
	r0.z = asint(dot(asfloat(r1), transpose(viewProj)[3]));
	r0.w = asint(dot(asfloat(r1), transpose(viewProj)[1]));
	r1.x = (asfloat(r0.y) < -(asfloat(r0.z))) ? -1 : 0;
	r0.y = (asfloat(r0.z) < asfloat(r0.y)) ? -1 : 0;
	r0.y = r0.y | r1.x;
	r1.x = (asfloat(r0.w) < -(asfloat(r0.z))) ? -1 : 0;
	r0.z = (asfloat(r0.z) < asfloat(r0.w)) ? -1 : 0;
	r0.y = r0.y | r1.x;
	r0.y = r0.z | r0.y;
	r0.x = r0.y & r0.x;
	r1.xyz = asint(patch[2].position.xyz);
	r1.w = 1065353216;
	r0.y = asint(dot(asfloat(r1), transpose(viewProj)[0]));
	r0.z = asint(dot(asfloat(r1), transpose(viewProj)[3]));
	r0.w = asint(dot(asfloat(r1), transpose(viewProj)[1]));
	r1.x = (asfloat(r0.y) < -(asfloat(r0.z))) ? -1 : 0;
	r0.y = (asfloat(r0.z) < asfloat(r0.y)) ? -1 : 0;
	r0.y = r0.y | r1.x;
	r1.x = (asfloat(r0.w) < -(asfloat(r0.z))) ? -1 : 0;
	r0.z = (asfloat(r0.z) < asfloat(r0.w)) ? -1 : 0;
	r0.y = r0.y | r1.x;
	r0.y = r0.z | r0.y;
	r0.x = r0.y & r0.x;
	r0.x = (r0.x != 0) ? 0 : asint(factor);
	o.edges[0] = asfloat(r0.x);
	o.edges[1] = asfloat(r0.x);
	o.edges[2] = asfloat(r0.x);
	o.inside = asfloat(r0.x);

	return o;
}

[domain("tri")]
[partitioning("integer")]
[outputtopology("triangle_ccw")]
[outputcontrolpoints(3)]
[patchconstantfunc("constants")]
HS_OUT main(InputPatch<HS_IN, 3> patch, uint sv_outputcontrolpointid : SV_OutputControlPointID)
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
