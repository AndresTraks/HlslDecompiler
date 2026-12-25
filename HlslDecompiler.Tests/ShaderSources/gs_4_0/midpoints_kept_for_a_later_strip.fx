cbuffer C : register(b0)
{
	float4x4 viewProj;
};

struct GS_IN
{
	float3 position : POSITION;
	float2 texcoord : TEXCOORD;
};

struct GS_OUT
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
};

[maxvertexcount(8)]
void main(triangle GS_IN i[3], inout TriangleStream<GS_OUT> stream)
{
	GS_OUT o;

	o.sv_position = mul(float4(i[0].position, 1), viewProj);
	o.texcoord = i[0].texcoord;
	stream.Append(o);
	float2 t0 = 0.5 * (i[0].texcoord + i[1].texcoord);
	float4 t1 = mul(float4(0.5 * (i[0].position + i[1].position), 1), viewProj);
	o.sv_position = t1;
	o.texcoord = t0;
	stream.Append(o);
	o.sv_position = mul(float4(0.5 * (i[0].position + i[2].position), 1), viewProj);
	o.texcoord = 0.5 * (i[0].texcoord + i[2].texcoord);
	stream.Append(o);
	float2 t2 = 0.5 * (i[1].texcoord + i[2].texcoord);
	float4 t3 = mul(float4(0.5 * (i[1].position + i[2].position), 1), viewProj);
	o.sv_position = t3;
	o.texcoord = t2;
	stream.Append(o);
	o.sv_position = mul(float4(i[2].position, 1), viewProj);
	o.texcoord = i[2].texcoord;
	stream.Append(o);
	stream.RestartStrip();
	o.sv_position = t1;
	o.texcoord = t0;
	stream.Append(o);
	o.sv_position = mul(float4(i[1].position, 1), viewProj);
	o.texcoord = i[1].texcoord;
	stream.Append(o);
	o.sv_position = t3;
	o.texcoord = t2;
	stream.Append(o);
}
