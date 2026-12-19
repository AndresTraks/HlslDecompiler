cbuffer cb : register(b0)
{
	float4x4 viewProj;
	float3 right;
	float3 up;
};

struct GS_IN
{
	float4 sv_position : SV_Position;
	float4 color : COLOR;
	float psize : PSIZE;
};

struct GS_OUT
{
	float4 sv_position : SV_Position;
	float4 color : COLOR;
	float2 texcoord : TEXCOORD;
};

[maxvertexcount(4)]
void main(point GS_IN i[1], inout TriangleStream<GS_OUT> stream)
{
	GS_OUT o;

	float3 t0 = i[0].psize * -right - i[0].psize * up + i[0].sv_position.xyz;
	o.sv_position = mul(float4(t0, 1), viewProj);
	o.color = i[0].color;
	o.texcoord = 0;
	stream.Append(o);
	float3 t1 = i[0].psize * right + i[0].psize * up + i[0].sv_position.xyz;
	o.sv_position = mul(float4(i[0].psize * right - i[0].psize * up + i[0].sv_position.xyz, 1), viewProj);
	o.color = i[0].color;
	o.texcoord = float2(1, 0);
	stream.Append(o);
	o.sv_position = mul(float4(i[0].psize * up - i[0].psize * right + i[0].sv_position.xyz, 1), viewProj);
	o.color = i[0].color;
	o.texcoord = float2(0, 1);
	stream.Append(o);
	o.sv_position = mul(float4(t1, 1), viewProj);
	o.color = i[0].color;
	o.texcoord = 1;
	stream.Append(o);
}
