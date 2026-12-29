float i;

struct GS_IN
{
	float4 sv_position : SV_Position;
};

struct GS_OUT
{
	float4 sv_position : SV_Position;
};

[maxvertexcount(3)]
void main(triangle GS_IN i_[3], inout TriangleStream<GS_OUT> stream)
{
	GS_OUT o;

	[loop]
	for (int j = 0; j < 3; j++) {
		o.sv_position = i * i_[j].sv_position;
		stream.Append(o);
	}
}
