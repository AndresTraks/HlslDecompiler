struct Face
{
	float4x4 viewProj;
};

ConstantBuffer<Face> faces[6] : register(b0, space1);

struct GS_IN
{
	float4 position : POSITION;
};

struct GS_OUT
{
	float4 sv_position : SV_Position;
	uint sv_rendertargetarrayindex : SV_RenderTargetArrayIndex;
};

[maxvertexcount(18)]
void main(triangle GS_IN i[3], inout TriangleStream<GS_OUT> stream)
{
	GS_OUT o;

	[loop]
	for (uint j = 0; j < 6; j++) {
		[loop]
		for (uint k = 0; k < 3; k++) {
			o.sv_position = mul(i[k].position, faces[j].viewProj);
			o.sv_rendertargetarrayindex = j;
			stream.Append(o);
		}
		stream.RestartStrip();
	}
}
