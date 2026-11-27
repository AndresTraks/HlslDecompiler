struct VS_OUT
{
	float weight[3] : WEIGHT;
};

VS_OUT main(float4 position : POSITION)
{
	VS_OUT o;

	o.weight[0] = position.x;
	o.weight[1] = position.y + position.y;
	o.weight[2] = position.w + position.z;

	return o;
}
