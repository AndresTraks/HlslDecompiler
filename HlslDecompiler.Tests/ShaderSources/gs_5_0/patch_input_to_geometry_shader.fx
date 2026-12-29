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

[maxvertexcount(3)]
void main(InputPatch<GS_IN, 3> i, inout TriangleStream<GS_OUT> stream)
{
	GS_OUT o;

	[loop]
	for (int j = 0; j < 3; j++) {
		o.sv_position = float4(i[j].position, 1);
		o.texcoord = 0.5 * i[j].texcoord;
		stream.Append(o);
	}
}
