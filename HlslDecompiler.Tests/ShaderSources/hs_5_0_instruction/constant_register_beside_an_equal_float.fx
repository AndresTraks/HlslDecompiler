cbuffer C : register(b0)
{
	float Factor;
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
	float3 position4 : POSITION4;
	float3 position5 : POSITION5;
	float3 position6 : POSITION6;
	float3 position7 : POSITION7;
	float3 position8 : POSITION8;
	float3 normal3 : NORMAL3;
	float3 normal4 : NORMAL4;
	float3 normal5 : NORMAL5;
};

HS_CONST constants(InputPatch<HS_IN, 3> patch)
{
	HS_CONST o;

	int4 r0;
	float4 r1;
	float r2;
	r0.x = asint(0);
	o.edges[0] = Factor;
	r0.x = asint(1);
	o.edges[1] = Factor;
	r0.x = asint(2);
	o.edges[2] = Factor;
	o.inside = Factor;
	r0.xy = -(0) + int2(1, 4);
	r0.z = ((uint)0 < 2) ? -1 : 0;
	r0.x = (r0.z != 0) ? r0.x : r0.y;
	r0.y = 0 + -1;
	r0.y = (r0.z != 0) ? asint(0) : r0.y;
	r1.xyz = -(patch[r0.y].position.xyz) + patch[r0.x].position.xyz;
	r0.xzw = asint(patch[r0.y].position.xyz * float3(2, 2, 2) + patch[r0.x].position.xyz);
	r1.x = dot(r1.xyz, patch[r0.y].normal.xyz);
	r0.xyz = asint(-(r1.xxx) * patch[r0.y].normal.xyz + asfloat(r0.xzw));
	r0.xyz = asint(asfloat(r0.xyz) * float3(0.333333343, 0.333333343, 0.333333343));
	r0.w = asint(0);
	o.position3 = asfloat(r0.xyz);
	r0.xy = -(1) + int2(1, 4);
	r0.z = ((uint)1 < 2) ? -1 : 0;
	r0.x = (r0.z != 0) ? r0.x : r0.y;
	r0.y = 1 + -1;
	r0.y = (r0.z != 0) ? asint(1) : r0.y;
	r1.xyz = -(patch[r0.y].position.xyz) + patch[r0.x].position.xyz;
	r0.xzw = asint(patch[r0.y].position.xyz * float3(2, 2, 2) + patch[r0.x].position.xyz);
	r1.x = dot(r1.xyz, patch[r0.y].normal.xyz);
	r0.xyz = asint(-(r1.xxx) * patch[r0.y].normal.xyz + asfloat(r0.xzw));
	r0.xyz = asint(asfloat(r0.xyz) * float3(0.333333343, 0.333333343, 0.333333343));
	r0.w = asint(1);
	o.position4 = asfloat(r0.xyz);
	r0.xy = -(2) + int2(1, 4);
	r0.z = ((uint)2 < 2) ? -1 : 0;
	r0.x = (r0.z != 0) ? r0.x : r0.y;
	r0.y = 2 + -1;
	r0.y = (r0.z != 0) ? asint(2) : r0.y;
	r1.xyz = -(patch[r0.y].position.xyz) + patch[r0.x].position.xyz;
	r0.xzw = asint(patch[r0.y].position.xyz * float3(2, 2, 2) + patch[r0.x].position.xyz);
	r1.x = dot(r1.xyz, patch[r0.y].normal.xyz);
	r0.xyz = asint(-(r1.xxx) * patch[r0.y].normal.xyz + asfloat(r0.xzw));
	r0.xyz = asint(asfloat(r0.xyz) * float3(0.333333343, 0.333333343, 0.333333343));
	r0.w = asint(2);
	o.position5 = asfloat(r0.xyz);
	r0.xy = -(3) + int2(1, 4);
	r0.z = ((uint)3 < 2) ? -1 : 0;
	r0.x = (r0.z != 0) ? r0.x : r0.y;
	r0.y = 3 + -1;
	r0.y = (r0.z != 0) ? asint(3) : r0.y;
	r1.xyz = -(patch[r0.y].position.xyz) + patch[r0.x].position.xyz;
	r0.xzw = asint(patch[r0.y].position.xyz * float3(2, 2, 2) + patch[r0.x].position.xyz);
	r1.x = dot(r1.xyz, patch[r0.y].normal.xyz);
	r0.xyz = asint(-(r1.xxx) * patch[r0.y].normal.xyz + asfloat(r0.xzw));
	r0.xyz = asint(asfloat(r0.xyz) * float3(0.333333343, 0.333333343, 0.333333343));
	r0.w = asint(3);
	o.position6 = asfloat(r0.xyz);
	r0.x = ((uint)0 < 1) ? -1 : 0;
	r0.x = (r0.x != 0) ? 0 : 2;
	r0.y = 0 + 2;
	r0.y = (uint)r0.y % 3;
	r1.xyz = -(patch[r0.y].position.xyz) + patch[r0.x].position.xyz;
	r0.xzw = asint(patch[r0.y].position.xyz * float3(2, 2, 2) + patch[r0.x].position.xyz);
	r1.x = dot(r1.xyz, patch[r0.y].normal.xyz);
	r0.xyz = asint(-(r1.xxx) * patch[r0.y].normal.xyz + asfloat(r0.xzw));
	r0.xyz = asint(asfloat(r0.xyz) * float3(0.333333343, 0.333333343, 0.333333343));
	r0.w = asint(0);
	o.position7 = asfloat(r0.xyz);
	r0.x = ((uint)1 < 1) ? -1 : 0;
	r0.x = (r0.x != 0) ? 0 : 2;
	r0.y = 1 + 2;
	r0.y = (uint)r0.y % 3;
	r1.xyz = -(patch[r0.y].position.xyz) + patch[r0.x].position.xyz;
	r0.xzw = asint(patch[r0.y].position.xyz * float3(2, 2, 2) + patch[r0.x].position.xyz);
	r1.x = dot(r1.xyz, patch[r0.y].normal.xyz);
	r0.xyz = asint(-(r1.xxx) * patch[r0.y].normal.xyz + asfloat(r0.xzw));
	r0.xyz = asint(asfloat(r0.xyz) * float3(0.333333343, 0.333333343, 0.333333343));
	r0.w = asint(1);
	o.position8 = asfloat(r0.xyz);
	r0.x = 0 + 1;
	r0.x = (uint)r0.x % 3;
	r0.y = asint(0);
	r1.xyz = patch[r0.y].normal.xyz + patch[r0.x].normal.xyz;
	r0.xzw = asint(-(patch[r0.y].position.xyz) + patch[r0.x].position.xyz);
	r1.w = dot(asfloat(r0.xzw), r1.xyz);
	r1.w = r1.w + r1.w;
	r2 = dot(asfloat(r0.xzw), asfloat(r0.xzw));
	r1.w = r1.w / r2.x;
	r0.xzw = asint(-(r1.www) * asfloat(r0.xzw) + r1.xyz);
	r1.x = dot(asfloat(r0.xzw), asfloat(r0.xzw));
	r1.x = rsqrt(r1.x);
	r0.xzw = asint(asfloat(r0.xzw) * r1.xxx);
	o.normal3 = asfloat(r0.xzw);
	r0.x = 1 + 1;
	r0.x = (uint)r0.x % 3;
	r0.y = asint(1);
	r1.xyz = patch[r0.y].normal.xyz + patch[r0.x].normal.xyz;
	r0.xzw = asint(-(patch[r0.y].position.xyz) + patch[r0.x].position.xyz);
	r1.w = dot(asfloat(r0.xzw), r1.xyz);
	r1.w = r1.w + r1.w;
	r2 = dot(asfloat(r0.xzw), asfloat(r0.xzw));
	r1.w = r1.w / r2.x;
	r0.xzw = asint(-(r1.www) * asfloat(r0.xzw) + r1.xyz);
	r1.x = dot(asfloat(r0.xzw), asfloat(r0.xzw));
	r1.x = rsqrt(r1.x);
	r0.xzw = asint(asfloat(r0.xzw) * r1.xxx);
	o.normal4 = asfloat(r0.xzw);
	r0.x = 2 + 1;
	r0.x = (uint)r0.x % 3;
	r0.y = asint(2);
	r1.xyz = patch[r0.y].normal.xyz + patch[r0.x].normal.xyz;
	r0.xzw = asint(-(patch[r0.y].position.xyz) + patch[r0.x].position.xyz);
	r1.w = dot(asfloat(r0.xzw), r1.xyz);
	r1.w = r1.w + r1.w;
	r2 = dot(asfloat(r0.xzw), asfloat(r0.xzw));
	r1.w = r1.w / r2.x;
	r0.xzw = asint(-(r1.www) * asfloat(r0.xzw) + r1.xyz);
	r1.x = dot(asfloat(r0.xzw), asfloat(r0.xzw));
	r1.x = rsqrt(r1.x);
	r0.xzw = asint(asfloat(r0.xzw) * r1.xxx);
	o.normal5 = asfloat(r0.xzw);

	return o;
}

[domain("tri")]
[partitioning("fractional_odd")]
[outputtopology("triangle_cw")]
[outputcontrolpoints(3)]
[patchconstantfunc("constants")]
HS_OUT main(InputPatch<HS_IN, 3> patch, uint sv_outputcontrolpointid : SV_OutputControlPointID)
{
	HS_OUT o;

	o.position = patch[sv_outputcontrolpointid].position;
	o.normal = patch[sv_outputcontrolpointid].normal;

	return o;
}
