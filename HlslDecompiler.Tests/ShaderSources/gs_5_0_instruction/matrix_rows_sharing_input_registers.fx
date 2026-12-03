struct GS_IN
{
	float2 position : POSITION;
	float2 extent : EXTENT;
	float weights[2] : WEIGHTS;
	row_major float2x1 offsets : OFFSETS;
};

struct GS_OUT
{
	float2 position : POSITION;
	float weight : WEIGHT;
	float offset : OFFSET;
};

[maxvertexcount(1)]
void main(point GS_IN i[1], inout PointStream<GS_OUT> stream)
{
	GS_OUT o;

	float2 r0;
	r0 = i[0].extent.xy + i[0].position.xy;
	o.position = r0.xy;
	o.weight = i[0].weights[1];
	o.offset = i[0].offsets[1];
	stream.Append(o);
}
