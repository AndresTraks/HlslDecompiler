cbuffer C : register(b0)
{
	float4x4 viewProj;
	float size;
};

struct GS_IN
{
	float3 position : POSITION;
	float4 color : COLOR;
};

struct GS_OUT
{
	float4 sv_position : SV_Position;
	float4 color : COLOR;
};

[maxvertexcount(2)]
void main(point GS_IN i[1], uint sv_primitiveid : SV_PrimitiveID, inout LineStream<GS_OUT> stream)
{
	GS_OUT o;

	float3 t0 = sv_primitiveid ? float3(0, size, 0) : float3(size, 0, 0);
	float3 t1 = t0 + i[0].position;
	o.sv_position = mul(float4(i[0].position - t0, 1), viewProj);
	o.color = i[0].color;
	stream.Append(o);
	o.sv_position = mul(float4(t1, 1), viewProj);
	o.color = i[0].color;
	stream.Append(o);
}
