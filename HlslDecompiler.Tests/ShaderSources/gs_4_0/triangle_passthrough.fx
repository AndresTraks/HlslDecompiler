struct GS_IN
{
	float4 sv_position : SV_Position;
	float3 normal : NORMAL;
};

struct GS_OUT
{
	float4 sv_position : SV_Position;
	float3 normal : NORMAL;
};

[maxvertexcount(3)]
void main(triangle GS_IN i[3], inout TriangleStream<GS_OUT> stream)
{
	GS_OUT o;

	[loop]
	for (int j = 0; j < 3; j++) {
		o.sv_position = i[j].sv_position;
		o.normal = i[j].normal;
		stream.Append(o);
	}
}
