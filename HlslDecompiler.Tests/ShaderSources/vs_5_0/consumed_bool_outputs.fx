ConsumeStructuredBuffer<bool> flags : register(u0);
ConsumeStructuredBuffer<bool2> pairs : register(u1);

struct VS_OUT
{
	bool flag : FLAG;
	bool2 pair : PAIR;
	float4 sv_position : SV_Position;
};

VS_OUT main(float4 position : POSITION)
{
	VS_OUT o;

	bool t0 = flags.Consume();
	bool2 t1 = pairs.Consume();
	o.flag = t0;
	o.pair = t1;
	o.sv_position = position;

	return o;
}
