cbuffer cb : register(b0)
{
	float4x4 viewProj;
	float shellLength;
};

struct GS_IN
{
	float3 position : POSITION;
	float3 normal : NORMAL;
	float2 texcoord : TEXCOORD;
};

struct GS_OUT
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
	float texcoord1 : TEXCOORD1;
};

[maxvertexcount(12)]
void main(triangle GS_IN i[3], inout TriangleStream<GS_OUT> stream)
{
	GS_OUT o;

	[unroll]
	for (int j = 0; j < 3; j++) {
		o.sv_position = mul(float4(i[j].position, 1), viewProj);
		o.texcoord = i[j].texcoord;
		o.texcoord1 = 0;
		stream.Append(o);
	}
	stream.RestartStrip();
	[unroll]
	for (int k = 1; k <= 3; k++) {
		[unroll]
		for (int n = 0; n <= 2; n++) {
			o.sv_position = mul(float4(0.25 * k * (i[n].normal * shellLength) + i[n].position, 1), viewProj);
			o.texcoord = i[n].texcoord;
			o.texcoord1 = 0.25 * k;
			stream.Append(o);
		}
		stream.RestartStrip();
	}
}
