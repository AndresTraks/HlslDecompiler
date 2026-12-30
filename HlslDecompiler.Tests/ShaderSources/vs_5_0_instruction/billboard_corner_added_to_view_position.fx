cbuffer cb : register(b0)
{
	float4x4 view;
	float4x4 proj;
};

static const float4 icb[6] =
{
	float4(-1, -1, 0, 0),
	float4(-1, 1, 0, 0),
	float4(1, 1, 0, 0),
	float4(-1, -1, 0, 0),
	float4(1, 1, 0, 0),
	float4(1, -1, 0, 0),
};

StructuredBuffer<float4> particles : register(t0);

struct VS_OUT
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
};

VS_OUT main(uint sv_vertexid : SV_VertexID)
{
	VS_OUT o;

	float4 r0;
	int4 r1;
	int3 r2;
	r0.zw = float2(0, 1);
	r1.x = (uint)sv_vertexid / 6;
	r2.x = (uint)sv_vertexid % 6;
	r1 = asint(particles[r1.x]);
	r0.xy = asfloat(r1.ww) * icb[r2.x].xy;
	o.texcoord = icb[r2.x].xy * float2(0.5, 0.5) + float2(0.5, 0.5);
	r1.w = 1065353216;
	r2.x = asint(dot(asfloat(r1), transpose(view)[0]));
	r2.y = asint(dot(asfloat(r1), transpose(view)[1]));
	r2.z = asint(dot(asfloat(r1), transpose(view)[2]));
	r0.xyz = r0.xyz + asfloat(r2.xyz);
	o.sv_position.x = dot(r0, transpose(proj)[0]);
	o.sv_position.y = dot(r0, transpose(proj)[1]);
	o.sv_position.z = dot(r0, transpose(proj)[2]);
	o.sv_position.w = dot(r0, transpose(proj)[3]);

	return o;
}
